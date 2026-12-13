using PS3Sharp.Cell.Rsx;
using System.Numerics;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Renderers
{
    internal interface IEmulatorRenderer : IDisposable
    {
        // WIP: Abstract renderer API
        internal enum ResourceBindResult
        {
            NotFound,
            AlreadyBound,
            Switched
        }

        internal void CreateVertexProgram(ulong vertexChecksum, string source);

        internal void CreateFragmentProgram(ulong fragmentChecksum, string source);

        internal void CreateProgram(ulong vertexChecksum, ulong fragmentChecksum, bool useProgram);

        internal ResourceBindResult TryUseProgram(ulong vertexChecksum, ulong fragmentChecksum);

        internal (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) AreShadersCompiled(ulong vertexChecksum, ulong fragmentChecksum);

        internal void CreateVertexBuffer(int location, RsxVertexBuffer vertexBuffer);

        internal ResourceBindResult TryBindVertexBuffer(int location, RsxVertexBuffer vertexBuffer);

        internal void CreateTexture(int location, RsxTexture texture);

        internal ResourceBindResult TryBindTexture(int location, RsxTexture texture);

        internal bool AddressIsSurface(uint address);

        internal bool SetVertexConstants(ReadOnlySpan<float> values);

        internal bool SetFragmentConstant(uint address, Vector4 value);

        internal void ClearColorBuffer();

        internal void ClearDepthBuffer();

        internal void ClearStencilBuffer();

        internal void SetClearColor(float r, float g, float b, float a);

        internal void SetBlendColor(float r, float g, float b, float a);

        internal void SetColorMask(bool r, bool g, bool b, bool a);

        internal void SetVertexBufferEnabled(int index, bool enabled);

        internal void SetBlending(bool enabled);

        internal void SetBlendEquation(GcmBlendEquation rgb, GcmBlendEquation alpha);

        internal void SetBlendSrcFactors(GcmBlendFactor srcFactor, GcmBlendFactor srcAlphaFactor);

        internal void SetBlendDestFactors(GcmBlendFactor destFactor, GcmBlendFactor destAlphaFactor);

        internal void SetDepthFunction(uint function);

        internal void SetDepthTest(bool enabled);

        internal void SetDepthMask(bool mask);

        internal void SetScissorHorizontal(int x, int width);

        internal void SetScissorVertical(int y, int height);

        internal void SetDrawingSurface(uint address);

        internal void IndexBatchDraw(GcmPrimitive mode, int count, GcmIndexArrayType indexArrayType, ReadOnlySpan<byte> indices);

        internal void VertexBatchDraw(GcmPrimitive mode, int first, int count);

        internal void DrawFrame(int width, int height);
    }
}
