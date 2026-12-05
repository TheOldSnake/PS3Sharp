using OpenTK.Graphics.OpenGL4;
using PS3Sharp.Cell.Rsx;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer
    {
        // Helpers for translating Rsx texture properties to GL
        private static ReadOnlySpan<int> GLSwizzleTable => [(int)All.Alpha, (int)All.Red, (int)All.Green, (int)All.Blue];

        private static PixelInternalFormat GetPixelInternalFormat(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                Nv40TclTexFormatFormatA8r8g8b8 => PixelInternalFormat.Rgba8,
                Nv40TclTexFormatFormatR5g6b5 => (PixelInternalFormat)All.Rgb565,
                Nv40TclTexFormatFormatG8b8 => PixelInternalFormat.Rg8,
                Nv40TclTexFormatFormatL8 => PixelInternalFormat.R8,
                Nv40TclTexFormatFormatDxt1 => PixelInternalFormat.CompressedRgbaS3tcDxt1Ext,
                Nv40TclTexFormatFormatDxt3 => PixelInternalFormat.CompressedRgbaS3tcDxt3Ext,
                Nv40TclTexFormatFormatDxt5 => PixelInternalFormat.CompressedRgbaS3tcDxt5Ext,
                _ => throw new NotImplementedException($"TODO: Texture Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static InternalFormat GetCompressedInternalFormat(RsxTexture texture)
        {
            // For GL.CompressedTexImage2D

            return texture.PixelFormatValue switch
            {
                Nv40TclTexFormatFormatDxt1 => InternalFormat.CompressedRgbaS3tcDxt1Ext, // CELL_GCM_TEXTURE_DXT1 - used by LBP and gta sa
                Nv40TclTexFormatFormatDxt3 => InternalFormat.CompressedRgbaS3tcDxt3Ext, // CELL_GCM_TEXTURE_DXT3 - used by gta sa
                Nv40TclTexFormatFormatDxt5 => InternalFormat.CompressedRgbaS3tcDxt5Ext, // CELL_GCM_TEXTURE_DXT3 - used by gta sa
                _ => throw new NotImplementedException($"[RSX] TODO: Texture Compressed Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static PixelFormat GetPixelFormat(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                Nv40TclTexFormatFormatA8r8g8b8 => PixelFormat.Bgra,// ARGB in big endian == BGRA
                Nv40TclTexFormatFormatR5g6b5 => PixelFormat.Rgb,
                Nv40TclTexFormatFormatG8b8 => PixelFormat.Rg,
                Nv40TclTexFormatFormatL8 => PixelFormat.Red,
                Nv40TclTexFormatFormatDxt1 => PixelFormat.Rgba,
                Nv40TclTexFormatFormatDxt3 => PixelFormat.Rgba,
                Nv40TclTexFormatFormatDxt5 => PixelFormat.Rgba,
                _ => throw new NotImplementedException($"[RSX] TODO: Texture Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static PixelType GetPixelType(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                Nv40TclTexFormatFormatR5g6b5 => PixelType.UnsignedShort565,
                _ => PixelType.UnsignedByte,
            };
        }

        private static TextureMinFilter GetMinFilter(RsxTexture texture)
        {
            uint minFilter = (texture.Filter >> 16) & 0xF;

            return minFilter switch
            {
                1 => TextureMinFilter.Nearest,
                2 => TextureMinFilter.Linear,
                3 => TextureMinFilter.NearestMipmapNearest,
                4 => TextureMinFilter.LinearMipmapNearest,
                5 => TextureMinFilter.NearestMipmapLinear,
                6 => TextureMinFilter.LinearMipmapLinear,
                _ => throw new Exception($"Unknown TexMinFilter = {minFilter}"),
            };
        }

        private static TextureMagFilter GetMagFilter(RsxTexture texture)
        {
            uint magFilter = (texture.Filter >> 24) & 0xF;

            return magFilter switch
            {
                1 => TextureMagFilter.Nearest,
                2 => TextureMagFilter.Linear,
                3 or 4 or 5 or 6 => TextureMagFilter.Nearest,    // These should be like MinFilter, but we don't have this.. ?
                _ => throw new Exception($"Unknown TexMagFilter = {magFilter}"),
            };
        }

        private static TextureWrapMode GetWrapS(RsxTexture texture)
        {
            uint wrapS = texture.Wrap & 0xFF;
            return GetWrap(wrapS);
        }

        private static TextureWrapMode GetWrapT(RsxTexture texture)
        {
            uint wrapT = (texture.Wrap >> 8) & 0xFF;
            return GetWrap(wrapT);
        }

        private static TextureWrapMode GetWrapR(RsxTexture texture)
        {
            uint wrapR = (texture.Wrap >> 16) & 0xFF;
            return GetWrap(wrapR);
        }

        private static TextureWrapMode GetWrap(uint wrap)
        {
            return wrap switch
            {
                1 => TextureWrapMode.Repeat,
                2 => TextureWrapMode.MirroredRepeat,
                3 => TextureWrapMode.ClampToEdge,
                4 => TextureWrapMode.ClampToBorder,
                5 or 6 or 7 or 8 => TextureWrapMode.Repeat,    // I don't know what to use here
                _ => throw new Exception($"Unknown Wrap = {wrap}"),
            };
        }
    }
}
