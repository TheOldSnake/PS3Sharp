using PS3Sharp.GuestMemory;
using System.Numerics;
using static PS3Sharp.Cell.Rsx.RsxConstants;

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

        internal GcmPrimitive BeginMode { get; set; }
        internal bool Begin { get; set; }

        internal bool BlendingEnabled { get; set; }
        internal bool DepthTestEnabled { get; set; }
        internal bool DepthMask { get; set; }
        internal GcmBlendEquation CurrentBlendMode { get; set; }
        internal GcmBlendFactor CurrentBlendSrcFactor { get; set; }
        internal GcmBlendFactor CurrentBlendSrcAlphaFactor { get; set; }
        internal GcmBlendFactor CurrentBlendDestFactor { get; set; }
        internal GcmBlendFactor CurrentBlendDestAlphaFactor { get; set; }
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

        internal RsxState(MemoryManager memoryManager, RealitySynthesizer rsx)
        {
            _memoryManager = memoryManager;
            IndexArray = new RsxIndexArray(_memoryManager);


            for (int i = 0; i < VertexBuffers.Length; i++)
            {
                VertexBuffers[i] = new RsxVertexBuffer(_memoryManager);
            }

            for (int i = 0; i < Textures.Length; i++)
            {
                Textures[i] = new RsxTexture(rsx);
            }
        }
    }
}
