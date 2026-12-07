using OpenTK.Graphics.OpenGL4;
using PS3Sharp.Cell.Rsx;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;
using static PS3Sharp.Cell.Rsx.RsxIndexArray;
using static PS3Sharp.Cell.Rsx.RsxState;
using static PS3Sharp.Cell.Rsx.RsxVertexBuffer;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer
    {
        // Helpers for translating Rsx properties to GL
        private static ReadOnlySpan<int> GLSwizzleTable => [(int)All.Alpha, (int)All.Red, (int)All.Green, (int)All.Blue];

        // Draw primitive helpers
        private static DrawElementsType GetDrawElementsType(IndexArrayType indexArrayType)
        {
            return indexArrayType switch
            {
                IndexArrayType.IndexArrayI32 => DrawElementsType.UnsignedInt,
                IndexArrayType.IndexArrayI16 => DrawElementsType.UnsignedShort,
                _ => throw new InvalidOperationException($"Unexpected index array type: {indexArrayType}"),
            };
        }

        private static PrimitiveType GetPrimitiveType(RsxPrimitive mode)
        {
            return mode switch
            {
                RsxPrimitive.Points        => PrimitiveType.Points,
                RsxPrimitive.Lines         => PrimitiveType.Lines,
                RsxPrimitive.LineLoop      => PrimitiveType.LineLoop,
                RsxPrimitive.LineStrip     => PrimitiveType.LineStrip,
                RsxPrimitive.Triangles     => PrimitiveType.Triangles,
                RsxPrimitive.TriangleStrip => PrimitiveType.TriangleStrip,
                RsxPrimitive.TriangleFan   => PrimitiveType.TriangleFan,
                RsxPrimitive.Quads         => PrimitiveType.Quads,
                _ => throw new NotImplementedException($"TODO Primitive: {mode}"),
            };
        }

        // Vertex buffer helpers
        private static VertexAttribPointerType GetAttribPointerType(RsxVertexBuffer vertexBuffer)
        {
            return vertexBuffer.AttribType switch
            {
                VertexFormatType.NormalizedSigned16  => VertexAttribPointerType.Short,
                VertexFormatType.Float32             => VertexAttribPointerType.Float,
                VertexFormatType.Float16             => VertexAttribPointerType.HalfFloat,
                VertexFormatType.NormalizedUnsigned8 => VertexAttribPointerType.UnsignedByte,
                VertexFormatType.Signed16            => VertexAttribPointerType.Short,
                VertexFormatType.Unsigned8           => VertexAttribPointerType.UnsignedByte,
                VertexFormatType.Compressed32        => VertexAttribPointerType.UnsignedInt10F11F11FRev,

                VertexFormatType.Undefined           => throw new InvalidDataException($"Undefined vertex attribute type"),

                _ => throw new NotImplementedException($"Unknown vertex attribute type: {vertexBuffer.AttribType}")
            };
        }

        // Texture helpers
        private static PixelInternalFormat GetPixelInternalFormat(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                Nv40TclTexFormatFormatA8r8g8b8 => PixelInternalFormat.Rgba8,
                Nv40TclTexFormatFormatR5g6b5   => (PixelInternalFormat)All.Rgb565,
                Nv40TclTexFormatFormatG8b8     => PixelInternalFormat.Rg8,
                Nv40TclTexFormatFormatL8       => PixelInternalFormat.R8,
                Nv40TclTexFormatFormatDxt1     => PixelInternalFormat.CompressedRgbaS3tcDxt1Ext,
                Nv40TclTexFormatFormatDxt3     => PixelInternalFormat.CompressedRgbaS3tcDxt3Ext,
                Nv40TclTexFormatFormatDxt5     => PixelInternalFormat.CompressedRgbaS3tcDxt5Ext,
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
                Nv40TclTexFormatFormatR5g6b5   => PixelFormat.Rgb,
                Nv40TclTexFormatFormatG8b8     => PixelFormat.Rg,
                Nv40TclTexFormatFormatL8       => PixelFormat.Red,
                Nv40TclTexFormatFormatDxt1     => PixelFormat.Rgba,
                Nv40TclTexFormatFormatDxt3     => PixelFormat.Rgba,
                Nv40TclTexFormatFormatDxt5     => PixelFormat.Rgba,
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

        // Blend helpers
        private static BlendingFactorSrc GetSrcBlendFactors(RsxBlendFactor factor)
        {
            return factor switch
            {
                RsxBlendFactor.Zero                  => BlendingFactorSrc.Zero,
                RsxBlendFactor.One                   => BlendingFactorSrc.One,
                RsxBlendFactor.SrcColor              => BlendingFactorSrc.SrcColor,
                RsxBlendFactor.OneMinusSrcColor      => BlendingFactorSrc.OneMinusSrcColor,
                RsxBlendFactor.SrcAlpha              => BlendingFactorSrc.SrcAlpha,
                RsxBlendFactor.OneMinusSrcAlpha      => BlendingFactorSrc.OneMinusSrcAlpha,
                RsxBlendFactor.DstAlpha              => BlendingFactorSrc.DstAlpha,
                RsxBlendFactor.OneMinusDstAlpha      => BlendingFactorSrc.OneMinusDstAlpha,
                RsxBlendFactor.DstColor              => BlendingFactorSrc.DstColor,
                RsxBlendFactor.OneMinusDstColor      => BlendingFactorSrc.OneMinusDstColor,
                RsxBlendFactor.SrcAlphaSaturate      => BlendingFactorSrc.SrcAlphaSaturate,
                RsxBlendFactor.ConstantColor         => BlendingFactorSrc.ConstantColor,
                RsxBlendFactor.OneMinusConstantColor => BlendingFactorSrc.OneMinusConstantColor,
                RsxBlendFactor.ConstantAlpha         => BlendingFactorSrc.ConstantAlpha,
                RsxBlendFactor.OneMinusConstantAlpha => BlendingFactorSrc.OneMinusConstantAlpha,
                _ => throw new NotImplementedException($"Unknown blend factor {factor}"),
            };
        }

        private static BlendingFactorDest GetDstBlendFactors(RsxBlendFactor factor)
        {
            return factor switch
            {
                RsxBlendFactor.Zero                  => BlendingFactorDest.Zero,
                RsxBlendFactor.One                   => BlendingFactorDest.One,
                RsxBlendFactor.SrcColor              => BlendingFactorDest.SrcColor,
                RsxBlendFactor.OneMinusSrcColor      => BlendingFactorDest.OneMinusSrcColor,
                RsxBlendFactor.SrcAlpha              => BlendingFactorDest.SrcAlpha,
                RsxBlendFactor.OneMinusSrcAlpha      => BlendingFactorDest.OneMinusSrcAlpha,
                RsxBlendFactor.DstAlpha              => BlendingFactorDest.DstAlpha,
                RsxBlendFactor.OneMinusDstAlpha      => BlendingFactorDest.OneMinusDstAlpha,
                RsxBlendFactor.DstColor              => BlendingFactorDest.DstColor,
                RsxBlendFactor.OneMinusDstColor      => BlendingFactorDest.OneMinusDstColor,
                RsxBlendFactor.SrcAlphaSaturate      => BlendingFactorDest.SrcAlphaSaturate,
                RsxBlendFactor.ConstantColor         => BlendingFactorDest.ConstantColor,
                RsxBlendFactor.OneMinusConstantColor => BlendingFactorDest.OneMinusConstantColor,
                RsxBlendFactor.ConstantAlpha         => BlendingFactorDest.ConstantAlpha,
                RsxBlendFactor.OneMinusConstantAlpha => BlendingFactorDest.OneMinusConstantAlpha,
                _ => throw new NotImplementedException($"Unknown blend factor {factor}"),
            };
        }

        private static BlendEquationMode GetBlendEquationMode(RsxBlendEquation equation)
        {
            return equation switch
            {
                RsxBlendEquation.Add             => BlendEquationMode.FuncAdd,
                RsxBlendEquation.Min             => BlendEquationMode.Min,
                RsxBlendEquation.Max             => BlendEquationMode.Max,
                RsxBlendEquation.Subtract        => BlendEquationMode.FuncSubtract,
                RsxBlendEquation.ReverseSubtract => BlendEquationMode.FuncReverseSubtract,

                // TODO
                _ => throw new NotImplementedException(),
            };
        }
    }
}
