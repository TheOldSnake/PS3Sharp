using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;
using PS3Sharp.Cell.Rsx;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Rsx.RsxState;
using static PS3Sharp.Renderers.IEmulatorRenderer;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer : IEmulatorRenderer, IDisposable
    {
        private readonly GameWindow _gameWindow;
        private readonly GLState _state = new();
        private readonly GLCache _cache = new();
        private uint[] _quadElements = new uint[1024];

        internal GLRenderer(GameWindow gameWindow)
        {
            _gameWindow = gameWindow;

            CreateGLObjects();

            CreateDefaultProgram();
            
            // Bind VAO
            GL.BindVertexArray(_state.VertexArrayObject);

            // Set default viewport
            GL.Viewport(0, 0, 1280, 720);

            // Enable depth function
            GL.Enable(EnableCap.DepthTest);
            GL.DepthFunc(DepthFunction.Lequal);

            // Disable scissor test by default
            GL.Disable(EnableCap.ScissorTest);

            // Set front face to clockwise by default
            GL.FrontFace(FrontFaceDirection.Cw);

            // Clear the screen
            GL.ClearColor(0.0f, 0.0f, 0.0f, 1.0f);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit | ClearBufferMask.StencilBufferBit);

            _gameWindow.SwapBuffers();
        }

        internal void SetDrawingSurface(uint address)
        {
            // Activate the fbo texture unit, we don't want to bind to one of the 16 units accidentally
            GL.ActiveTexture(TextureUnit.Texture0 + _state.FboTextureUnit);

            // If we created it before we can bind directly 
            if (_cache.TryGetSurface(address, out Surface surface))
            {
                GL.BindFramebuffer(FramebufferTarget.DrawFramebuffer, surface.FboHandle);
                GL.FramebufferTexture2D(FramebufferTarget.DrawFramebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, surface.TextureHandle, 0);
            }
            else
            {
                // Create/bind a new surface
                surface = CreateSurface();
                _cache.AddSurface(address, surface);
            }

            _state.LastBoundFbo = surface.FboHandle;

            // Bind our depth texture (I don't know if we need to create one per target)
            GL.FramebufferTexture2D(FramebufferTarget.Framebuffer, FramebufferAttachment.DepthAttachment, TextureTarget.Texture2D, _state.DepthTexture, 0);

            // Reset to texture unit 0, this is probably not needed
            GL.ActiveTexture(TextureUnit.Texture0);
        }

        internal bool UploadConstant(float[] values)
        {
            int c_location = GL.GetUniformLocation(_state.CurrentProgramHandle, $"c[0]");
            const int count = 468;

            if (c_location != -1)
            {
                GL.Uniform4(c_location, count, values);
                return true;
            }

            return false;
        }

        internal bool UploadUniform4(string name, Vector4 value)
        {
            int location = GL.GetUniformLocation(_state.CurrentProgramHandle, name);

            if (location != -1)
            {
                GL.Uniform4(location, value.X, value.Y, value.Z, value.W);
                return true;
            }

            return false;
        }

        internal void UploadUniform3(string name, Vector3 value)
        {
            int location = GL.GetUniformLocation(_state.CurrentProgramHandle, name);

            if (location == -1)
            {
                return;
            }

            GL.Uniform3(location, value.X, value.Y, value.Z);
        }

        internal void UploadUniform2I(string name, Vector2 value)
        {
            int location = GL.GetUniformLocation(_state.CurrentProgramHandle, name);

            if (location == -1)
            {
                return;
            }

            GL.Uniform2(location, (int)value.X, (int)value.Y);
        }

        internal void SetTextureView(int tex, PixelInternalFormat pixelInternalFormat, int numLevels, int numLayers)
        {
            GL.TextureView(tex, TextureTarget.Texture2D, 0, pixelInternalFormat, 0, numLevels, 0, numLayers);
        }

        internal void SetPixelStoreParameters(int swapBytes, int unpackRowLength)
        {
            if (_state.UnpackSwapBytes != swapBytes)
            {
                _state.UnpackSwapBytes = swapBytes;
                GL.PixelStore(PixelStoreParameter.UnpackSwapBytes, _state.UnpackSwapBytes);
            }

            if (_state.UnpackRowLength != unpackRowLength)
            {
                _state.UnpackRowLength = unpackRowLength;
                GL.PixelStore(PixelStoreParameter.UnpackRowLength, _state.UnpackRowLength);
            }
        }

        internal void ClearColorBuffer()
        {
            GL.Clear(ClearBufferMask.ColorBufferBit);
        }

        internal void ClearDepthBuffer()
        {
            GL.Clear(ClearBufferMask.DepthBufferBit);
        }

        internal void ClearStencilBuffer()
        {
            GL.Clear(ClearBufferMask.StencilBufferBit);
        }

        internal void SetClearColor(float r, float g, float b, float a)
        {
            Vector4 color = new(r, g, b, a);

            if (_state.ClearColor != color)
            {
                _state.ClearColor = color;
                GL.ClearColor(r, g, b, a);
            }
        }

        internal void SetBlendColor(float r, float g, float b, float a)
        {
            Vector4 color = new(r, g, b, a);

            if (_state.BlendColor != color)
            {
                _state.BlendColor = color;
                GL.BlendColor(r, g, b, a);
            }
        }

        internal void SetColorMask(bool r, bool g, bool b, bool a)
        {
            Span<bool> currentMask = _state.ColorMask;
            Span<bool> newMask = [r, g, b, a];

            if (!newMask.SequenceEqual(currentMask))
            {
                newMask.CopyTo(currentMask);
                GL.ColorMask(r, g, b, a);
            }
        }

        internal void EnableAttrib(int index)
        {
            GL.EnableVertexAttribArray(index);
        }

        internal void DisableAttrib(int index)
        {
            GL.DisableVertexAttribArray(index);
        }

        internal void EnableBlending()
        {
            GL.Enable(EnableCap.Blend);
        }

        internal void DisableBlending()
        {
            GL.Disable(EnableCap.Blend);
        }

        internal void SetBlendFactors(RsxState.RsxBlendFactor srcFactor, RsxState.RsxBlendFactor dstFactor, RsxState.RsxBlendFactor srcAlphaFactor, RsxState.RsxBlendFactor dstAlphaFactor)
        {
            BlendingFactorSrc src = GetSrcBlendFactors(srcFactor);
            BlendingFactorSrc srcAlpha = GetSrcBlendFactors(srcAlphaFactor);

            BlendingFactorDest dst = GetDstBlendFactors(dstFactor);
            BlendingFactorDest dstAlpha = GetDstBlendFactors(dstAlphaFactor);

            GL.BlendFuncSeparate(src, dst, srcAlpha, dstAlpha);
        }

        internal void SetBlendEquation(RsxState.RsxBlendEquation rgb, RsxState.RsxBlendEquation alpha)
        {
            BlendEquationMode rgbMode = GetBlendEquationMode(rgb);
            BlendEquationMode alphaMode = GetBlendEquationMode(rgb);

            GL.BlendEquationSeparate(rgbMode, alphaMode);
        }

        internal void EnabelDepthTest()
        {
            GL.Enable(EnableCap.DepthTest);
        }

        internal void DisableDepthTest()
        {
            GL.Disable(EnableCap.DepthTest);
        }

        internal void SetDepthFunction(DepthFunction function)
        {
            GL.DepthFunc(function);
        }

        internal void SetDepthMask(bool mask)
        {
            GL.DepthMask(mask);
        }

        internal void SetScissor(int x, int y, int width, int height)
        {
            GL.Scissor(x, y, width, height);
        }

        internal void SetIndexList<T>(ReadOnlySpan<T> indices) where T : unmanaged
        {
            // TODO: Cache this
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _state.ElementBufferObject);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length * Unsafe.SizeOf<T>(), ref MemoryMarshal.GetReference(indices), BufferUsageHint.StreamDraw);
        }

        internal void SetIndexList<T>(List<T> indices) where T : unmanaged
        {
            Span<T> indicesAsSpan = CollectionsMarshal.AsSpan<T>(indices);
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _state.ElementBufferObject);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indicesAsSpan.Length * Unsafe.SizeOf<T>(), ref indicesAsSpan[0], BufferUsageHint.StreamDraw);
        }

        internal void DrawElements(RsxState.RsxPrimitive mode, int count, RsxIndexArray.IndexArrayType indexArrayType)
        {
            DrawElementsType type = GetDrawElementsType(indexArrayType);
            PrimitiveType primitive = GetPrimitiveType(mode);
            GL.DrawElements(primitive, count, type, 0);
        }

        internal void DrawArrays(RsxState.RsxPrimitive mode, int first, int count)
        {
            PrimitiveType primitive = GetPrimitiveType(mode);

            if (primitive != PrimitiveType.Quads)
            {
                GL.DrawArrays(primitive, first, count);
            }
            else
            {
                // Special handling for quads
                ReadOnlySpan<uint> indices = BuildQuadIndices(count);
                GL.BindBuffer(BufferTarget.ElementArrayBuffer, _state.ElementBufferObject);
                GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length * Unsafe.SizeOf<int>(), ref MemoryMarshal.GetReference(indices), BufferUsageHint.StreamDraw);
                GL.DrawElements(PrimitiveType.Triangles, indices.Length, DrawElementsType.UnsignedInt, 0);
            }
        }

        public void CreateVertexProgram(ulong vertexChecksum, string source)
        {
            int handle = CompileShader(ShaderType.VertexShader, source);
            _cache.AddVertexProgram(vertexChecksum, handle);
        }

        public void CreateFragmentProgram(ulong fragmentChecksum, string source)
        {
            int handle = CompileShader(ShaderType.FragmentShader, source);
            _cache.AddFragmentProgram(fragmentChecksum, handle);
        }

        public void CreateProgram(ulong vertexChecksum, ulong fragmentChecksum, bool useProgram)
        {
            // Ensure both shaders are compiled and cached
            if (!_cache.TryGetVertexProgram(vertexChecksum, out int vertexHandle))
            {
                throw new InvalidOperationException($"[GLRenderer] Vertex shader was not compiled");
            }

            if (!_cache.TryGetFragmentProgram(fragmentChecksum, out int fragmentHandle))
            {
                throw new InvalidOperationException($"[GLRenderer] Fragment shader was not compiled");
            }

            // Create a new program
            GL.UseProgram(0);
            int programHandle = GL.CreateProgram();

            // Attach shaders
            GL.AttachShader(programHandle, vertexHandle);
            GL.AttachShader(programHandle, fragmentHandle);

            // Link
            Link(programHandle);

            // Add to cache
            _cache.AddProgram((vertexChecksum, fragmentChecksum), programHandle);

            if (useProgram)
            {
                _state.CurrentProgramHandle = programHandle;
                _state.CurrentVertexShaderHandle = vertexHandle;
                _state.CurrentFragmentShaderHandle = fragmentHandle;
                GL.UseProgram(_state.CurrentProgramHandle);
            }
        }

        public ProgramUseResult TryUseProgram(ulong vertexChecksum, ulong fragmentChecksum)
        {
            if (_cache.TryGetProgram((vertexChecksum, fragmentChecksum), out int handle))
            {
                bool isDifferentProgram = SwitchProgram(handle);
                return isDifferentProgram ? ProgramUseResult.Switched : ProgramUseResult.AlreadyActive;
            }

            return ProgramUseResult.NotFound;
        }

        public (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) AreShadersCompiled(ulong vertexChecksum, ulong fragmentChecksum)
        {
            return (_cache.TryGetVertexProgram(vertexChecksum, out _), _cache.TryGetFragmentProgram(fragmentChecksum, out _));
        }

        public void CreateVertexBuffer(int location, RsxVertexBuffer vertexBuffer)
        {
            // Data is ready in the scratch buffer
            ReadOnlySpan<byte> vertexData = vertexBuffer.Data;
            int handle = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, handle);

            SetVertexAttributes(location, vertexBuffer);
            GL.BufferData(BufferTarget.ArrayBuffer, vertexData.Length, ref MemoryMarshal.GetReference(vertexData), BufferUsageHint.StreamDraw);

            // Add a cache entry
            _cache.AddVertexBuffer(vertexBuffer.CacheKey, handle);
        }

        public bool TryBindVertexBuffer(int location, RsxVertexBuffer vertexBuffer)
        {
            if (_cache.TryGetVertexBuffer(vertexBuffer.CacheKey, out int handle))
            {
                // we should add a check, this handle might be already bound
                GL.BindBuffer(BufferTarget.ArrayBuffer, handle);
                SetVertexAttributes(location, vertexBuffer);

                return true;
            }

            return false;
        }

        public void CreateTexture(int location, RsxTexture texture)
        {
            ReadOnlySpan<byte> data = texture.Data;

            // Create GL texture and bind it
            int handle = GL.GenTexture(); 
            BindTexture(location, handle, flip: 0);

            int width = (int)texture.Width;
            int height = (int)texture.Height;
            PixelInternalFormat pixelInternalFormat = GetPixelInternalFormat(texture);

            // Upload data, this is probably the most expensive operation
            if (texture.IsCompressed)
            {
                InternalFormat internalFormat = GetCompressedInternalFormat(texture);
                UploadCompressedTextureData(internalFormat, width, height, data);
            }
            else
            {
                int pitchInBytes = (int)texture.Pitch;
                int bytesPerPixel = texture.BytesPerPixel;
                int pitchInPixels = pitchInBytes / bytesPerPixel;

                PixelType pixelType = GetPixelType(texture);
                PixelFormat pixelFormat = GetPixelFormat(texture);

                // For NV40TCL_TEX_FORMAT_FORMAT_R5G6B5
                bool needsSwapBytes = pixelType == PixelType.UnsignedShort565;
                UploadTextureData<byte>(pixelInternalFormat, width, height, pitchInPixels, pixelFormat, pixelType, data, needsSwapBytes);
            }

            // Set wrap, filters, and swizzle parameters
            SetTextureParameters(texture);

            // Generate all MipMap levels
            GL.GenerateMipmap(GenerateMipmapTarget.Texture2D);

            // Add the texture to the cache
            _cache.AddTexture(texture.CacheKey, handle);
        }
        
        public bool TryBindTexture(int location, RsxTexture texture)
        {
            return texture.IsSurface ? TryBindSurface(location, texture) : TryBindRegularTexture(location, texture);
        }

        public bool AddressIsSurface(uint address) => _cache.TryGetSurface(address, out _);

        public void DrawFrame(int width, int height)
        {
            // Blit the last draw FBO into the screen
            // we can also draw a square instrad of GL.BlitFramebuffer
            GL.BindFramebuffer(FramebufferTarget.ReadFramebuffer, _state.LastBoundFbo);
            GL.BindFramebuffer(FramebufferTarget.DrawFramebuffer, 0);

            GL.BlitFramebuffer(0, 0, width, height, 0, 0, width, height, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
            _gameWindow.SwapBuffers();
        }

        private void ResetTextureSwizzle()
        {
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleA, (int)All.Alpha);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleR, (int)All.Red);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleG, (int)All.Green);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleB, (int)All.Blue);
        }

        private void UploadTextureData<T>(PixelInternalFormat internalFormat, int width, int height, int pitchPixels,
            PixelFormat format, PixelType type, ReadOnlySpan<T> data, bool swapBytes) where T : unmanaged
        {
            if (data.IsEmpty)
            {
                return;
            }

            int swapParameter = swapBytes ? 1 : 0;
            int unpackRowLength = pitchPixels == width ? 0 : pitchPixels;
            SetPixelStoreParameters(swapParameter, unpackRowLength);

            ref T dataReference = ref MemoryMarshal.GetReference(data);
            GL.TexImage2D(TextureTarget.Texture2D, 0, internalFormat, width, height, 0, format, type, ref dataReference);
        }

        private void UploadCompressedTextureData<T>(InternalFormat internalFormat, int width, int height, ReadOnlySpan<T> data) where T : unmanaged
        {
            if (data.IsEmpty)
            {
                return;
            }

            SetPixelStoreParameters(0, 0);
            GL.CompressedTexImage2D(TextureTarget.Texture2D, 0, internalFormat, width, height, 0, data.Length, ref MemoryMarshal.GetReference(data));
        }

        private bool TryBindRegularTexture(int location, RsxTexture texture)
        {
            if (_cache.TryGetTexture(texture.CacheKey, out int glTexHandle))
            {
                BindTexture(location, glTexHandle, flip: 0);
                return true;
            }

            return false;
        }

        private bool TryBindSurface(int location, RsxTexture texture)
        {
            if (_cache.TryGetSurface(texture.Address, out Surface surface))
            {
                BindTexture(location, surface.TextureHandle, flip: 1);
                return true;
            }

            return false;
        }

        private void CreateGLObjects()
        {
            // Create VAO and EBO
            _state.VertexArrayObject = GL.GenVertexArray();
            _state.ElementBufferObject = GL.GenBuffer();

            // Global parameters
            GL.PixelStore(PixelStoreParameter.UnpackAlignment, 1);
            GL.PixelStore(PixelStoreParameter.PackAlignment, 1);

            // Create depth texture
            _state.DepthTexture = GL.GenTexture();
            GL.BindTexture(TextureTarget.Texture2D, _state.DepthTexture);
            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.DepthComponent24, 1280, 720, 0, PixelFormat.DepthComponent, PixelType.Float, 0);
        }

        private void BindTexture(int index, int handle, int flip)
        {
            int samplerLocation = GL.GetUniformLocation(_state.CurrentProgramHandle, $"u_tex{index}");
            int flipBoolLocation = GL.GetUniformLocation(_state.CurrentProgramHandle, $"u_flip_tex_flags[{index}]");

            // Activate the texture unit and bind the texture object to it
            TextureUnit textureUnit = TextureUnit.Texture0 + index;
            GL.ActiveTexture(textureUnit);
            GL.BindTexture(TextureTarget.Texture2D, handle);

            // Assign the sampler to the texture unit index
            GL.Uniform1(samplerLocation, index);

            // Assign the flip flag
            GL.Uniform1(flipBoolLocation, flip);
        }

        private ReadOnlySpan<uint> BuildQuadIndices(int quadCount)
        {
            // Size check
            int required = quadCount * 6;

            if (required > _quadElements.Length)
            {
                Array.Resize(ref _quadElements, required);
            }

            Span<uint> indices = _quadElements.AsSpan(0, required);

            for (int i = 0; i < quadCount; i++)
            {
                int v = i * 4;     // First vertex of this quad
                int idx = i * 6;   // First index slot

                // Create 2 triangles
                indices[idx + 0] = (uint)(v + 0);
                indices[idx + 1] = (uint)(v + 1);
                indices[idx + 2] = (uint)(v + 2);

                indices[idx + 3] = (uint)(v + 2);
                indices[idx + 4] = (uint)(v + 3);
                indices[idx + 5] = (uint)(v + 0);
            }

            return indices;
        }

        private static void SetTextureParameters(RsxTexture texture)
        {
            // Set wrap mode and min/mag filter
            TextureWrapMode wrapS = GetWrapS(texture);
            TextureWrapMode wrapT = GetWrapT(texture);
            TextureMinFilter minFilter = GetMinFilter(texture);
            TextureMagFilter magFilter = GetMagFilter(texture);

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)wrapS);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)wrapT);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)minFilter);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)magFilter);

            // Set swizzle parameters
            RsxTexture.RsxSwizzle swizzle = texture.Swizzle;

            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleR, GLSwizzleTable[(int)swizzle.R]);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleG, GLSwizzleTable[(int)swizzle.G]);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleB, GLSwizzleTable[(int)swizzle.B]);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureSwizzleA, GLSwizzleTable[(int)swizzle.A]);
        }

        private static void SetVertexAttributes(int location, RsxVertexBuffer vertexBuffer)
        {
            int size = vertexBuffer.IsCompressed ? 3 : (int)vertexBuffer.NumberOfElements;
            bool isNormalized = !vertexBuffer.IsCompressed && vertexBuffer.IsNormalized;
            VertexAttribPointerType attribType = GetAttribPointerType(vertexBuffer);

            GL.VertexAttribPointer(
               index: location,          // layout(location = X)
               size: size,
               type: attribType,
               normalized: isNormalized,
               stride: 0,
               offset: 0
            );
        }

        private static Surface CreateSurface()
        {
            int fbo = GL.GenFramebuffer();
            int tex = GL.GenTexture();

            GL.BindTexture(TextureTarget.Texture2D, tex);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapS, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureWrapT, (int)TextureWrapMode.ClampToEdge);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMinFilter, (int)TextureMinFilter.Nearest);
            GL.TexParameter(TextureTarget.Texture2D, TextureParameterName.TextureMagFilter, (int)TextureMagFilter.Nearest);

            GL.TexImage2D(TextureTarget.Texture2D, 0, PixelInternalFormat.Rgba, 1280, 720, 0, PixelFormat.Bgra, PixelType.UnsignedByte, 0);

            // Bind and clear
            GL.BindFramebuffer(FramebufferTarget.DrawFramebuffer, fbo);
            GL.FramebufferTexture2D(FramebufferTarget.DrawFramebuffer, FramebufferAttachment.ColorAttachment0, TextureTarget.Texture2D, tex, 0);
            GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit | ClearBufferMask.StencilBufferBit);

            return new(fbo, tex);
        }

        private void CreateDefaultProgram()
        {
            int vertex = CompileShader(ShaderType.VertexShader, DefaultShaders.DefaultVertexShader);
            int fragment = CompileShader(ShaderType.FragmentShader, DefaultShaders.DefaultFragmentShader);

            _state.CurrentVertexShaderHandle = vertex;
            _state.CurrentFragmentShaderHandle = fragment;

            // Create a new program
            GL.UseProgram(0);
            _state.CurrentProgramHandle = GL.CreateProgram();

            // Attach shaders
            GL.AttachShader(_state.CurrentProgramHandle, _state.CurrentVertexShaderHandle);
            GL.AttachShader(_state.CurrentProgramHandle, _state.CurrentFragmentShaderHandle);

            // Link and use program
            Link(_state.CurrentProgramHandle);
            GL.UseProgram(_state.CurrentProgramHandle);

            _state.DefaultGLProgram = _state.CurrentProgramHandle;
        }

        private static int CompileShader(ShaderType type, string source)
        {
            int shader = GL.CreateShader(type);

            GL.ShaderSource(shader, source);
            GL.CompileShader(shader);
            GL.GetShader(shader, ShaderParameter.CompileStatus, out int code);  // Check for compilation errors

            if (code != (int)All.True)
            {
                string infoLog = GL.GetShaderInfoLog(shader);
                throw new Exception($"Error occurred whilst compiling Shader({shader}).\n\n{infoLog}");
            }
            else
            {
                Console.WriteLine("[OpenGL] Shader compiled!");
            }

            return shader;
        }

        private static void Link(int program)
        {
            //Link the program
            GL.LinkProgram(program);
            GL.GetProgram(program, GetProgramParameterName.LinkStatus, out int code);    // Check for linking errors

            if (code != (int)All.True)
            {
                throw new Exception($"Error occurred whilst linking Program({program})");
            }
        }

        private bool SwitchProgram(int handle)
        {
            if (_state.CurrentProgramHandle != handle)
            {
                _state.CurrentProgramHandle = handle;
                GL.UseProgram(_state.CurrentProgramHandle);
                return true;
            }

            return false;
        }

        public void Dispose()
        {
            Console.WriteLine($"[GLRenderer] Disposing GL objects");

            GL.DeleteVertexArray(_state.VertexArrayObject);
            GL.DeleteTexture(_state.DepthTexture);
            GL.DeleteBuffer(_state.ElementBufferObject);

            _cache.Dispose();
        }
    }
}