using PS3Sharp.Cell.Rsx;

namespace PS3Sharp.Renderers
{
    internal interface IEmulatorRenderer
    {
        // TODO: Abstract renderer API
        internal enum ProgramUseResult
        {
            NotFound,
            AlreadyActive,
            Switched
        }

        internal void CreateVertexProgram(ulong vertexChecksum, string source);

        internal void CreateFragmentProgram(ulong fragmentChecksum, string source);

        internal void CreateProgram(ulong vertexChecksum, ulong fragmentChecksum, bool useProgram);

        internal ProgramUseResult TryUseProgram(ulong vertexChecksum, ulong fragmentChecksum);

        internal (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) AreShadersCompiled(ulong vertexChecksum, ulong fragmentChecksum);

        internal void CreateVertexBuffer(int location, RsxVertexBuffer vertexBuffer);

        internal bool TryBindVertexBuffer(int location, RsxVertexBuffer vertexBuffer);

        internal void CreateTexture(int location, RsxTexture texture);

        internal bool TryBindTexture(int location, RsxTexture texture);

        internal bool AddressIsSurface(uint address);

        internal void DrawFrame(int width, int height);
    }
}
