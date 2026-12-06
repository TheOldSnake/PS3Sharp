using PS3Sharp.GuestMemory;
using System.Numerics;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RsxState
    {
        private readonly MemoryManager _memoryManager;

        internal uint CurrentSemaphoreOffset { get; set; }
        internal uint CurrentSemaphoreLocation { get; set; }
        internal RsxVertexBuffer[] VertexBuffers { get; } = new RsxVertexBuffer[16];
        internal RsxTexture[] Textures { get; } = new RsxTexture[16];
        internal RsxIndexArray IndexArray { get; }

        internal uint PointX { get; set; }
        internal uint PointY { get; set; }
        internal uint DestOffset { get; set; }

        internal RsxPrimitive BeginMode { get; set; }
        internal bool Begin { get; set; }

        internal bool BlendingEnabled { get; set; }
        internal bool DepthTestEnabled { get; set; }
        internal bool DepthMask { get; set; }
        internal RsxBlendEquation CurrentBlendMode { get; set; }
        internal RsxBlendFactor CurrentBlendSrcFactor { get; set; }
        internal RsxBlendFactor CurrentBlendSrcAlphaFactor { get; set; }
        internal RsxBlendFactor CurrentBlendDestFactor { get; set; }
        internal RsxBlendFactor CurrentBlendDestAlphaFactor { get; set; }
        internal uint ScissorX { get; set; }
        internal uint ScissorY { get; set; }
        internal uint ScissorWidth { get; set; }
        internal uint ScissorHeight { get; set; }
        internal float[] Constants { get; } = new float[468 * 4]; // 468 of vec4
        internal bool ConstantsDirty { get; set; }
        internal bool ShaderProgramHasChanged { get; set; }
        internal Dictionary<uint, Vector4> AllUniforms { get; } = [];   // Dictionary of all uniforms and their values

        internal Vector2 SurfaceClip { get; set; }
        internal bool SurfaceClipDirty { get; set; }

        internal Vector4 ViewPortOffset { get; set; }
        internal bool ViewPortOffsetDirty { get; set; }

        internal Vector4 ViewPortScale { get; set; }
        internal bool ViewPortScaleDirty { get; set; }

        internal uint SurfaceAOffset;
        internal uint SurfaceALocation;
        internal bool FrameDirty { get; set; }

        internal enum RsxPrimitive : int
        {
            Points = 1,
            Lines = 2,
            LineLoop = 3,
            LineStrip = 4,
            Triangles = 5,
            TriangleStrip = 6,
            TriangleFan = 7,
            Quads = 8,
            QuadStrip = 9,
            Polygon = 10
        }

        internal enum RsxBlendFactor : int
        {
            Zero = 0x00000000,
            One = 0x00000001,

            SrcColor = 0x00000300,
            OneMinusSrcColor = 0x00000301,
            SrcAlpha = 0x00000302,
            OneMinusSrcAlpha = 0x00000303,

            DstAlpha = 0x00000304,
            OneMinusDstAlpha = 0x00000305,
            DstColor = 0x00000306,
            OneMinusDstColor = 0x00000307,
            SrcAlphaSaturate = 0x00000308,

            ConstantColor = 0x00008001,
            OneMinusConstantColor = 0x00008002,
            ConstantAlpha = 0x00008003,
            OneMinusConstantAlpha = 0x00008004,
        }

        internal enum RsxBlendEquation : int
        {
            Add = 0x00008006,
            Min = 0x00008007,
            Max = 0x00008008,
            Subtract = 0x0000800A,
            ReverseSubtract = 0x0000800B,
            ReverseSubtractSigned = 0x0000F005,
            AddSigned = 0x0000F006,
            ReverseAddSigned = 0x0000F007,
        }

        internal RsxState(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
            IndexArray = new RsxIndexArray(_memoryManager);
        }
    }
}
