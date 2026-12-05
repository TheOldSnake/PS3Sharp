using OpenTK.Graphics.OpenGL4;
using PS3Sharp.Cell.Rsx;
using static PS3Sharp.Cell.Rsx.RsxVertexBuffer;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer
    {
        private static VertexAttribPointerType GetAttribPointerType(RsxVertexBuffer vertexBuffer)
        {
            return vertexBuffer.AttribType switch
            {
                VertexFormatType.NormalizedSigned16 => VertexAttribPointerType.Short,
                VertexFormatType.Float32 => VertexAttribPointerType.Float,
                VertexFormatType.Float16 => VertexAttribPointerType.HalfFloat,
                VertexFormatType.NormalizedUnsigned8 => VertexAttribPointerType.UnsignedByte,
                VertexFormatType.Signed16 => VertexAttribPointerType.Short,
                VertexFormatType.Unsigned8 => VertexAttribPointerType.UnsignedByte,
                VertexFormatType.Compressed32 => VertexAttribPointerType.UnsignedInt10F11F11FRev,

                VertexFormatType.Undefined => throw new InvalidDataException($"Undefined vertex attribute type"),

                _ => throw new NotImplementedException($"Unknown vertex attribute type: {vertexBuffer.AttribType}")
            };
        }
    }
}
