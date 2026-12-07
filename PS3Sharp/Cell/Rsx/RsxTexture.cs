using PS3Sharp.GuestMemory;
using System.IO.Hashing;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxTexture(RealitySynthesizer rsx)
    {
        // Dictionary key
        internal readonly record struct TextureCacheKey(uint Address, uint Width, uint Height, ulong Hash);

        internal readonly struct RsxSwizzle
        {
            internal readonly SwizzleChannel A { get; init; }
            internal readonly SwizzleChannel R { get; init; }
            internal readonly SwizzleChannel G { get; init; }
            internal readonly SwizzleChannel B { get; init; }
        }

        internal enum SwizzleChannel : int
        {
            A = 0,
            R = 1,
            G = 2,
            B = 3,
        }

        private static readonly string[] _swizzleStringTable = ["a", "r", "g", "b"];
        internal static readonly RsxSwizzle DefaultSwizzle = new()
        {
            A = SwizzleChannel.A,
            R = SwizzleChannel.R,
            G = SwizzleChannel.G,
            B = SwizzleChannel.B,
        };

        // Data buffer
        private byte[] _data = new byte[4 * 1024];
        private int _lastSize;

        // Atributes 
        internal uint Address => rsx.OffsetToAddress(Offset, MemoryLocation); // Final address
        internal uint Offset { get; set; }         // Offset in memory     
        internal uint MemoryLocation { get; set; } // RSX memory or CELL
        internal uint Format { get; set; }
        internal uint Filter { get; set; }
        internal uint Wrap { get; set; }
        internal uint SwizzleValue { get; set; }
        internal uint Width { get; set; }
        internal uint Height { get; set; }
        internal uint Pitch { get; set; }
        internal uint Depth { get; set; }
        internal bool IsEnabled { get; set; }

        internal TextureCacheKey CacheKey { get; set; } = new();

        internal RsxSwizzle Swizzle => GetSwizzle();
        internal uint PixelFormatValue => Format & 0x00001F00;
        internal bool IsSurface => rsx.AddressIsSurface(Address);
        internal bool IsCompressed => 
            PixelFormatValue == Nv40TclTexFormatFormatDxt1 ||
            PixelFormatValue == Nv40TclTexFormatFormatDxt3 || 
            PixelFormatValue == Nv40TclTexFormatFormatDxt5;

        internal int BytesPerPixel => GetBytesPerPixel();

        // This will return the last texture data if no fetch happened
        internal ReadOnlySpan<byte> Data => _data.AsSpan(0, _lastSize);

        internal void FetchTextureData(MemoryManager memoryManager)
        {
            // Size check & update
            int size = IsCompressed ? GetCompressedSize() : (int)(Pitch * Height);
            _lastSize = size;

            if (size > _data.Length)
            {
                Array.Resize(ref _data, size);
            }

            Span<byte> buffer = _data.AsSpan(0, size);

            // Read a copy of the texture into the buffer
            memoryManager.CopyBufferFromVirtualMemory(Address, buffer);

            // Update the key
            UpdateHashKey(buffer);
        }

        private RsxSwizzle GetSwizzle()
        {
            uint pixelFormat = PixelFormatValue;
            int swizzle = (int)SwizzleValue;

            // the encoding index here is reversed (WZYX)
            // check NV40TCL_TEX_SWIZZLE_S1 in PSL1GHT
            int sw_a = swizzle & 3;
            int sw_r = (swizzle >> 2) & 3;
            int sw_g = (swizzle >> 4) & 3;
            int sw_b = (swizzle >> 6) & 3;

            // Compressed texture
            if (IsCompressed)
            {
                return DefaultSwizzle;
            }

            // CELL_GCM_TEXTURE_B8 is a single channel format,
            // we use the RED channel for all of them
            if (pixelFormat == Nv40TclTexFormatFormatL8)
            {
                return new RsxSwizzle 
                {
                    A = SwizzleChannel.R,
                    R = SwizzleChannel.R,
                    G = SwizzleChannel.R,
                    B = SwizzleChannel.R,
                };
            }

            // NV40TCL_TEX_FORMAT_FORMAT_G8B8 
            if (pixelFormat == Nv40TclTexFormatFormatG8b8)
            {
                return new RsxSwizzle 
                {
                    A = SwizzleChannel.R, 
                    R = SwizzleChannel.G, 
                    G = SwizzleChannel.R, 
                    B = SwizzleChannel.G
                };
            }

            // TODO: Handle more special cases

            if (pixelFormat == Nv40TclTexFormatFormatA8r8g8b8 && !IsSurface)
            {
                // For A8R8G8B8 mode we used BGRA which sets the color channels correctly
                // We have to reverse the swizzle lookup because our tabel is ARGB, but the indexer is BRGA
                return new RsxSwizzle
                {
                    A = (SwizzleChannel)(3 - sw_a),
                    R = (SwizzleChannel)(3 - sw_r),
                    G = (SwizzleChannel)(3 - sw_g),
                    B = (SwizzleChannel)(3 - sw_b)
                };
            }

            // For modes that were uploaded with normal RGBA, the channels are already reversed due to the memory being big endian
            // so we keep the indexer reversed too, so it matches the channels
            return new RsxSwizzle
            {
                A = (SwizzleChannel)sw_a,
                R = (SwizzleChannel)sw_r,
                G = (SwizzleChannel)sw_g,
                B = (SwizzleChannel)sw_b
            };
        }

        private int GetBytesPerPixel()
        {
            return PixelFormatValue switch
            {
                Nv40TclTexFormatFormatA8r8g8b8 => 4,
                Nv40TclTexFormatFormatR5g6b5 => 2,
                Nv40TclTexFormatFormatG8b8 => 2,
                Nv40TclTexFormatFormatL8 => 1,
                _ => throw new NotImplementedException($"[RSX] TODO: Texture Format = 0x{PixelFormatValue:X8}"),
            };
        }

        private int GetCompressedSize()
        {
            // DXT texture is divided into 4×4 blocks
            // the size of a single tile is either 8 or 16 bytes depending on the type

            float width = Width;
            float height = Height;

            int blocksWidth = (int)Math.Ceiling(width / 4.0f);  // How many blocks wide
            int blockHeight = (int)Math.Ceiling(height / 4.0f); // How many blocks high

            int bytesPerBlock = PixelFormatValue switch
            {
                Nv40TclTexFormatFormatDxt1 => 8,
                Nv40TclTexFormatFormatDxt3 => 16,
                Nv40TclTexFormatFormatDxt5 => 16,
                _ => throw new Exception($"Texture format 0x{PixelFormatValue:X8} is not compressed"),
            };

            return blocksWidth * blockHeight * bytesPerBlock;
        }

        private void UpdateHashKey(ReadOnlySpan<byte> data)
        {
            CacheKey = new()
            {
                Address = Address,
                Width = Width,
                Height = Height,
                Hash = XxHash3.HashToUInt64(data)
            };
        }

        internal void PrintInfo(int location)
        {
            Console.WriteLine($"Texture[{location}] addr = 0x{Address:X8} w = {Width} h = {Height} pitch = {Pitch} swizzle = 0x{SwizzleValue:X} Format = 0x{Format:X8}");
        }
    }
}
