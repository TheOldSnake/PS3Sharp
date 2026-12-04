using OpenTK.Graphics.OpenGL4;
using PS3Sharp.Cell.Rsx;
using static PS3Sharp.Renderers.GLBackend.GLRenderer;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed class GLCache : IDisposable
    {
        // Cache lookup dictionaries

        // Shaders and programs cache
        private readonly Dictionary<(ulong vertexChecksum, ulong fragmentChecksum), int> _compiledPrograms = [];
        private readonly Dictionary<ulong, int> _compiledVertexShaders = [];
        private readonly Dictionary<ulong, int> _compiledFragmentShaders = [];

        // Surface address to fbo/texture mapping
        private readonly Dictionary<uint, Surface> _surfaces = [];

        // Texture cache
        private readonly Dictionary<RsxTexture.TextureCacheKey, int> _textureCache = [];

        // Texture swizzle cache (lookup by GL texture handle)
        private readonly Dictionary<int, RsxTexture.Swizzle> _textureSwizzleCache = [];

        // Vertex buffer cache
        private readonly Dictionary<RsxVertexBuffer.VertexCacheKey, int> _vertexCache = [];

        // Helpers
        internal bool TryGetProgram((ulong vertexChecksum, ulong fragmentChecksum) checksums, out int handle) => _compiledPrograms.TryGetValue(checksums, out handle);

        internal bool TryGetVertexProgram(ulong vertexChecksum, out int handle) => _compiledVertexShaders.TryGetValue(vertexChecksum, out handle);

        internal bool TryGetFragmentProgram(ulong fragmentChecksum, out int handle) => _compiledFragmentShaders.TryGetValue(fragmentChecksum, out handle);

        internal bool TryGetSurface(uint address, out Surface surface) => _surfaces.TryGetValue(address, out surface);

        internal bool TryGetTexture(RsxTexture.TextureCacheKey key, out int handle) => _textureCache.TryGetValue(key, out handle);

        internal bool TryGetVertexBuffer(RsxVertexBuffer.VertexCacheKey key, out int handle) => _vertexCache.TryGetValue(key, out handle);

        internal bool TryGetTextureSwizzle(int handle, out RsxTexture.Swizzle swizzle) => _textureSwizzleCache.TryGetValue(handle, out swizzle);

        internal void AddProgram((ulong vertexChecksum, ulong fragmentChecksum) checksums, int handle) => _compiledPrograms[checksums] = handle;

        internal void AddVertexProgram(ulong vertexChecksum, int handle) => _compiledVertexShaders[vertexChecksum] = handle;

        internal void AddFragmentProgram(ulong fragmentChecksum, int handle) => _compiledFragmentShaders[fragmentChecksum] = handle;

        internal void AddSurface(uint address, Surface surface) => _surfaces[address] = surface;

        internal void AddTexture(RsxTexture.TextureCacheKey key, int handle) => _textureCache[key] = handle;

        internal void AddVertexBuffer(RsxVertexBuffer.VertexCacheKey key, int handle) => _vertexCache[key] = handle;

        internal void AddTextureSwizzle(int handle, RsxTexture.Swizzle swizzle) => _textureSwizzleCache[handle] = swizzle;

        internal void ClearCacheEntries()
        {
            _compiledPrograms.Clear();
            _compiledVertexShaders.Clear();
            _compiledFragmentShaders.Clear();
            _surfaces.Clear();
            _textureCache.Clear();
            _vertexCache.Clear();
            _textureSwizzleCache.Clear();
        }

        public void Dispose()
        {
            // Dispose cached objects
            foreach (int vertexBuffer in _vertexCache.Values)
            {
                GL.DeleteBuffer(vertexBuffer);
            }

            foreach (int texture in _textureCache.Values)
            {
                GL.DeleteTexture(texture);
            }

            foreach (Surface surface in _surfaces.Values)
            {
                GL.DeleteFramebuffer(surface.FboHandle);
                GL.DeleteTexture(surface.TextureHandle);
            }

            foreach (int vertexShader in _compiledVertexShaders.Values)
            {
                GL.DeleteShader(vertexShader);
            }

            foreach (int fragmentShader in _compiledFragmentShaders.Values)
            {
                GL.DeleteShader(fragmentShader);
            }

            foreach (int program in _compiledPrograms.Values)
            {
                GL.DeleteProgram(program);
            }

            ClearCacheEntries();
        }
    }
}
