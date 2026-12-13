using PS3Sharp.GuestMemory;
using System.IO.Hashing;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxTexture(RealitySynthesizer rsx)
    {
        // Dictionary key
        internal readonly record struct TextureCacheKey(uint Address, uint Width, uint Height, ulong Hash);

        internal readonly struct RsxSwizzle
        {
            internal readonly GcmSwizzleChannel A { get; init; }
            internal readonly GcmSwizzleChannel R { get; init; }
            internal readonly GcmSwizzleChannel G { get; init; }
            internal readonly GcmSwizzleChannel B { get; init; }
        }

        private static readonly string[] _swizzleStringTable = ["a", "r", "g", "b"];
        internal static readonly RsxSwizzle DefaultSwizzle = new()
        {
            A = GcmSwizzleChannel.A,
            R = GcmSwizzleChannel.R,
            G = GcmSwizzleChannel.G,
            B = GcmSwizzleChannel.B,
        };

        // Data buffer
        private byte[] _data = new byte[4 * 1024];
        private int _lastSize;

        // Atributes 
        internal uint Address => rsx.OffsetToAddress(Offset, (GcmLocation)MemoryLocation); // Final address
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
        internal GcmTextureFormat PixelFormatValue => (GcmTextureFormat)(Format & 0x00001F00);
        internal bool IsSurface => rsx.AddressIsSurface(Address);
        internal bool IsCompressed => 
            PixelFormatValue == GcmTextureFormat.Dxt1 ||
            PixelFormatValue == GcmTextureFormat.Dxt3 || 
            PixelFormatValue == GcmTextureFormat.Dxt5;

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
            GcmTextureFormat pixelFormat = PixelFormatValue;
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
            if (pixelFormat == GcmTextureFormat.L8)
            {
                return new RsxSwizzle 
                {
                    A = GcmSwizzleChannel.R,
                    R = GcmSwizzleChannel.R,
                    G = GcmSwizzleChannel.R,
                    B = GcmSwizzleChannel.R,
                };
            }

            // NV40TCL_TEX_FORMAT_FORMAT_G8B8 
            if (pixelFormat == GcmTextureFormat.G8b8)
            {
                return new RsxSwizzle 
                {
                    A = GcmSwizzleChannel.R, 
                    R = GcmSwizzleChannel.G, 
                    G = GcmSwizzleChannel.R, 
                    B = GcmSwizzleChannel.G
                };
            }

            // TODO: Handle more special cases

            if (pixelFormat == GcmTextureFormat.A8r8g8b8 && !IsSurface)
            {
                // For A8R8G8B8 mode we used BGRA which sets the color channels correctly
                // We have to reverse the swizzle lookup because our tabel is ARGB, but the indexer is BRGA
                return new RsxSwizzle
                {
                    A = (GcmSwizzleChannel)(3 - sw_a),
                    R = (GcmSwizzleChannel)(3 - sw_r),
                    G = (GcmSwizzleChannel)(3 - sw_g),
                    B = (GcmSwizzleChannel)(3 - sw_b)
                };
            }

            // For modes that were uploaded with normal RGBA, the channels are already reversed due to the memory being big endian
            // so we keep the indexer reversed too, so it matches the channels
            return new RsxSwizzle
            {
                A = (GcmSwizzleChannel)sw_a,
                R = (GcmSwizzleChannel)sw_r,
                G = (GcmSwizzleChannel)sw_g,
                B = (GcmSwizzleChannel)sw_b
            };
        }

        private int GetBytesPerPixel()
        {
            return PixelFormatValue switch
            {
                GcmTextureFormat.A8r8g8b8 => 4,
                GcmTextureFormat.R5g6b5 => 2,
                GcmTextureFormat.G8b8 => 2,
                GcmTextureFormat.L8 => 1,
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
                GcmTextureFormat.Dxt1 => 8,
                GcmTextureFormat.Dxt3 => 16,
                GcmTextureFormat.Dxt5 => 16,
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
