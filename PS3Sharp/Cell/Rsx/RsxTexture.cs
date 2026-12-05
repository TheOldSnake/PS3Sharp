using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.IO.Hashing;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxTexture(RealitySynthesizer rsx)
    {
        internal readonly record struct Swizzle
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

        internal readonly record struct TextureCacheKey
        {
            internal readonly uint Address { get; init; }
            internal readonly uint Width { get; init; }
            internal readonly uint Height { get; init; }
            internal readonly ulong Hash { get; init; }
        }

        private static readonly string[] _swizzleStringTable = ["a", "r", "g", "b"];
        internal static readonly Swizzle DefaultSwizzle = new()
        {
            A = SwizzleChannel.A,
            R = SwizzleChannel.R,
            G = SwizzleChannel.G,
            B = SwizzleChannel.B,
        };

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

        internal uint PixelFormatValue => Format & 0x00001F00;
        internal bool IsSurface => rsx.AddressIsSurface(Address);

        internal ScratchBuffer ScratchBuffer { get; } = new ScratchBuffer();
        internal TextureCacheKey CacheKey = new();

        internal int GetSizeInBytes()
        {
            int pitch = (int)Pitch;
            int height = (int)Height;
            return IsCompressed() ? GetCompressedSize() : pitch * height;
        }

        internal Span<byte> GetScratchData()
        {
            int sizeInBytes = GetSizeInBytes();
            Span<byte> data = ScratchBuffer.RequestBuffer<byte>(sizeInBytes);
            return data;
        }

        internal Span<byte> GetLastScratchData()
        {
            return ScratchBuffer.GetLastRequestedBuffer<byte>();
        }

        internal int GetBytesPerPixel()
        {
            switch (PixelFormatValue)
            {
                case Nv40TclTexFormatFormatA8r8g8b8: return 4;
                case Nv40TclTexFormatFormatR5g6b5: return 2;
                case Nv40TclTexFormatFormatG8b8: return 2;
                case Nv40TclTexFormatFormatL8: return 1;

                default:
                    throw new NotImplementedException($"[RSX] TODO: Texture Format = 0x{PixelFormatValue:X8}");
            }
        }

        internal bool IsCompressed()
        {
            uint pixelFormat = PixelFormatValue;

            bool isCompressed =
                pixelFormat == Nv40TclTexFormatFormatDxt1 ||
                pixelFormat == Nv40TclTexFormatFormatDxt3 ||
                pixelFormat == Nv40TclTexFormatFormatDxt5;

            return isCompressed;
        }

        internal int GetCompressedSize()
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

        internal Swizzle GetSwizzle()
        {

            uint pixelFormat = PixelFormatValue;
            int swizzle = (int)SwizzleValue;

            // the encoding index here is reversed (WZYX)
            // check NV40TCL_TEX_SWIZZLE_S1 in PSL1GHT
            int sw_a = (swizzle & 3);
            int sw_r = ((swizzle >> 2) & 3);
            int sw_g = ((swizzle >> 4) & 3);
            int sw_b = ((swizzle >> 6) & 3);

            // Compressed texture
            if (IsCompressed())
            {
                return DefaultSwizzle;
            }

            // CELL_GCM_TEXTURE_B8 is a single channel format,
            // we use the RED channel for all of them
            if (pixelFormat == Nv40TclTexFormatFormatL8)
            {
                return new Swizzle 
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
                return new Swizzle 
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
                return new Swizzle
                {
                    A = (SwizzleChannel)(3 - sw_a),
                    R = (SwizzleChannel)(3 - sw_r),
                    G = (SwizzleChannel)(3 - sw_g),
                    B = (SwizzleChannel)(3 - sw_b)
                };
            }

            // For modes that were uploaded with normal RGBA, the channels are already reversed due to the memory being big endian
            // so we keep the indexer reversed too, so it matches the channels
            return new Swizzle
            {
                A = (SwizzleChannel)sw_a,
                R = (SwizzleChannel)sw_r,
                G = (SwizzleChannel)sw_g,
                B = (SwizzleChannel)sw_b
            };
        }

        internal void FetchTextureData(MemoryManager memoryManager)
        {
            Span<byte> destination = GetScratchData();

            // Read a copy of the texture into the scratch buffer
            memoryManager.CopyBufferFromVirtualMemory(Address, destination);
        }

        internal void UpdateHashKey()
        {
            ReadOnlySpan<byte> data = GetLastScratchData();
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
