using OpenTK.Graphics.OpenGL4;
using PS3Sharp.Cell.Rsx;
using static PS3Sharp.Cell.Rsx.RsxConstants;
namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer
    {
        // Helpers for translating Rsx properties to GL
        private static ReadOnlySpan<int> GLSwizzleTable => [(int)All.Alpha, (int)All.Red, (int)All.Green, (int)All.Blue];

        // Draw primitive helpers
        private static DrawElementsType GetDrawElementsType(GcmIndexArrayType indexArrayType)
        {
            return indexArrayType switch
            {
                GcmIndexArrayType.IndexArrayI32 => DrawElementsType.UnsignedInt,
                GcmIndexArrayType.IndexArrayI16 => DrawElementsType.UnsignedShort,
                _ => throw new InvalidOperationException($"Unexpected index array type: {indexArrayType}"),
            };
        }

        private static PrimitiveType GetPrimitiveType(GcmPrimitive mode)
        {
            return mode switch
            {
                GcmPrimitive.Points        => PrimitiveType.Points,
                GcmPrimitive.Lines         => PrimitiveType.Lines,
                GcmPrimitive.LineLoop      => PrimitiveType.LineLoop,
                GcmPrimitive.LineStrip     => PrimitiveType.LineStrip,
                GcmPrimitive.Triangles     => PrimitiveType.Triangles,
                GcmPrimitive.TriangleStrip => PrimitiveType.TriangleStrip,
                GcmPrimitive.TriangleFan   => PrimitiveType.TriangleFan,
                GcmPrimitive.Quads         => PrimitiveType.Quads,
                _ => throw new NotImplementedException($"TODO Primitive: {mode}"),
            };
        }

        // Vertex buffer helpers
        private static VertexAttribPointerType GetAttribPointerType(RsxVertexBuffer vertexBuffer)
        {
            return vertexBuffer.AttribType switch
            {
                GcmVertexFormat.NormalizedSigned16  => VertexAttribPointerType.Short,
                GcmVertexFormat.Float32             => VertexAttribPointerType.Float,
                GcmVertexFormat.Float16             => VertexAttribPointerType.HalfFloat,
                GcmVertexFormat.NormalizedUnsigned8 => VertexAttribPointerType.UnsignedByte,
                GcmVertexFormat.Signed16            => VertexAttribPointerType.Short,
                GcmVertexFormat.Unsigned8           => VertexAttribPointerType.UnsignedByte,
                GcmVertexFormat.Compressed32        => VertexAttribPointerType.UnsignedInt10F11F11FRev,

                GcmVertexFormat.Undefined           => throw new InvalidDataException($"Undefined vertex attribute type"),

                _ => throw new NotImplementedException($"Unknown vertex attribute type: {vertexBuffer.AttribType}")
            };
        }

        // Texture helpers
        private static PixelInternalFormat GetPixelInternalFormat(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                GcmTextureFormat.A8r8g8b8 => PixelInternalFormat.Rgba8,
                GcmTextureFormat.R5g6b5   => (PixelInternalFormat)All.Rgb565,
                GcmTextureFormat.G8b8     => PixelInternalFormat.Rg8,
                GcmTextureFormat.L8       => PixelInternalFormat.R8,
                GcmTextureFormat.Dxt1     => PixelInternalFormat.CompressedRgbaS3tcDxt1Ext,
                GcmTextureFormat.Dxt3     => PixelInternalFormat.CompressedRgbaS3tcDxt3Ext,
                GcmTextureFormat.Dxt5     => PixelInternalFormat.CompressedRgbaS3tcDxt5Ext,
                _ => throw new NotImplementedException($"TODO: Texture Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static InternalFormat GetCompressedInternalFormat(RsxTexture texture)
        {
            // For GL.CompressedTexImage2D

            return texture.PixelFormatValue switch
            {
                GcmTextureFormat.Dxt1 => InternalFormat.CompressedRgbaS3tcDxt1Ext, // CELL_GCM_TEXTURE_DXT1 - used by LBP and gta sa
                GcmTextureFormat.Dxt3 => InternalFormat.CompressedRgbaS3tcDxt3Ext, // CELL_GCM_TEXTURE_DXT3 - used by gta sa
                GcmTextureFormat.Dxt5 => InternalFormat.CompressedRgbaS3tcDxt5Ext, // CELL_GCM_TEXTURE_DXT3 - used by gta sa
                _ => throw new NotImplementedException($"[RSX] TODO: Texture Compressed Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static PixelFormat GetPixelFormat(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                GcmTextureFormat.A8r8g8b8 => PixelFormat.Bgra,// ARGB in big endian == BGRA
                GcmTextureFormat.R5g6b5   => PixelFormat.Rgb,
                GcmTextureFormat.G8b8     => PixelFormat.Rg,
                GcmTextureFormat.L8       => PixelFormat.Red,
                GcmTextureFormat.Dxt1     => PixelFormat.Rgba,
                GcmTextureFormat.Dxt3     => PixelFormat.Rgba,
                GcmTextureFormat.Dxt5     => PixelFormat.Rgba,
                _ => throw new NotImplementedException($"[RSX] TODO: Texture Format = 0x{texture.PixelFormatValue:X8}"),
            };
        }

        private static PixelType GetPixelType(RsxTexture texture)
        {
            return texture.PixelFormatValue switch
            {
                GcmTextureFormat.R5g6b5 => PixelType.UnsignedShort565,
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
        private static BlendingFactorSrc GetSrcBlendFactors(GcmBlendFactor factor)
        {
            return factor switch
            {
                GcmBlendFactor.Zero                  => BlendingFactorSrc.Zero,
                GcmBlendFactor.One                   => BlendingFactorSrc.One,
                GcmBlendFactor.SrcColor              => BlendingFactorSrc.SrcColor,
                GcmBlendFactor.OneMinusSrcColor      => BlendingFactorSrc.OneMinusSrcColor,
                GcmBlendFactor.SrcAlpha              => BlendingFactorSrc.SrcAlpha,
                GcmBlendFactor.OneMinusSrcAlpha      => BlendingFactorSrc.OneMinusSrcAlpha,
                GcmBlendFactor.DstAlpha              => BlendingFactorSrc.DstAlpha,
                GcmBlendFactor.OneMinusDstAlpha      => BlendingFactorSrc.OneMinusDstAlpha,
                GcmBlendFactor.DstColor              => BlendingFactorSrc.DstColor,
                GcmBlendFactor.OneMinusDstColor      => BlendingFactorSrc.OneMinusDstColor,
                GcmBlendFactor.SrcAlphaSaturate      => BlendingFactorSrc.SrcAlphaSaturate,
                GcmBlendFactor.ConstantColor         => BlendingFactorSrc.ConstantColor,
                GcmBlendFactor.OneMinusConstantColor => BlendingFactorSrc.OneMinusConstantColor,
                GcmBlendFactor.ConstantAlpha         => BlendingFactorSrc.ConstantAlpha,
                GcmBlendFactor.OneMinusConstantAlpha => BlendingFactorSrc.OneMinusConstantAlpha,
                _ => throw new NotImplementedException($"Unknown blend factor {factor}"),
            };
        }

        private static BlendingFactorDest GetDestBlendFactors(GcmBlendFactor factor)
        {
            return factor switch
            {
                GcmBlendFactor.Zero                  => BlendingFactorDest.Zero,
                GcmBlendFactor.One                   => BlendingFactorDest.One,
                GcmBlendFactor.SrcColor              => BlendingFactorDest.SrcColor,
                GcmBlendFactor.OneMinusSrcColor      => BlendingFactorDest.OneMinusSrcColor,
                GcmBlendFactor.SrcAlpha              => BlendingFactorDest.SrcAlpha,
                GcmBlendFactor.OneMinusSrcAlpha      => BlendingFactorDest.OneMinusSrcAlpha,
                GcmBlendFactor.DstAlpha              => BlendingFactorDest.DstAlpha,
                GcmBlendFactor.OneMinusDstAlpha      => BlendingFactorDest.OneMinusDstAlpha,
                GcmBlendFactor.DstColor              => BlendingFactorDest.DstColor,
                GcmBlendFactor.OneMinusDstColor      => BlendingFactorDest.OneMinusDstColor,
                GcmBlendFactor.SrcAlphaSaturate      => BlendingFactorDest.SrcAlphaSaturate,
                GcmBlendFactor.ConstantColor         => BlendingFactorDest.ConstantColor,
                GcmBlendFactor.OneMinusConstantColor => BlendingFactorDest.OneMinusConstantColor,
                GcmBlendFactor.ConstantAlpha         => BlendingFactorDest.ConstantAlpha,
                GcmBlendFactor.OneMinusConstantAlpha => BlendingFactorDest.OneMinusConstantAlpha,
                _ => throw new NotImplementedException($"Unknown blend factor {factor}"),
            };
        }

        private static BlendEquationMode GetBlendEquationMode(GcmBlendEquation equation)
        {
            return equation switch
            {
                GcmBlendEquation.Add             => BlendEquationMode.FuncAdd,
                GcmBlendEquation.Min             => BlendEquationMode.Min,
                GcmBlendEquation.Max             => BlendEquationMode.Max,
                GcmBlendEquation.Subtract        => BlendEquationMode.FuncSubtract,
                GcmBlendEquation.ReverseSubtract => BlendEquationMode.FuncReverseSubtract,

                // TODO
                _ => throw new NotImplementedException(),
            };
        }
    }
}
