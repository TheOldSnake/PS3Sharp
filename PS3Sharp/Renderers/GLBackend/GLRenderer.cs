using OpenTK.Graphics.OpenGL4;
using OpenTK.Windowing.Desktop;
using PS3Sharp.Cell.Rsx;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Rsx.RsxConstants;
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

        public void SetDrawingSurface(uint address)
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

        public bool SetVertexConstants(ReadOnlySpan<float> values)
        {
            int bufferLocation = GL.GetUniformLocation(_state.CurrentProgramHandle, $"c[0]");
            const int count = 468;

            if (bufferLocation != -1)
            {
                GL.Uniform4(bufferLocation, count, ref MemoryMarshal.GetReference(values));
                return true;
            }

            return false;
        }

        public void ClearColorBuffer()
        {
            GL.Clear(ClearBufferMask.ColorBufferBit);
        }

        public void ClearDepthBuffer()
        {
            GL.Clear(ClearBufferMask.DepthBufferBit);
        }

        public void ClearStencilBuffer()
        {
            GL.Clear(ClearBufferMask.StencilBufferBit);
        }

        public void SetClearColor(float r, float g, float b, float a)
        {
            Vector4 color = new(r, g, b, a);

            if (_state.ClearColor != color)
            {
                _state.ClearColor = color;
                GL.ClearColor(r, g, b, a);
            }
        }

        public void SetBlendColor(float r, float g, float b, float a)
        {
            Vector4 color = new(r, g, b, a);

            if (_state.BlendColor != color)
            {
                _state.BlendColor = color;
                GL.BlendColor(r, g, b, a);
            }
        }

        public void SetColorMask(bool r, bool g, bool b, bool a)
        {
            Span<bool> currentMask = _state.ColorMask;
            Span<bool> newMask = [r, g, b, a];

            if (!newMask.SequenceEqual(currentMask))
            {
                newMask.CopyTo(currentMask);
                GL.ColorMask(r, g, b, a);
            }
        }

        public void SetVertexBufferEnabled(int index, bool enabled)
        {
            if (_state.CurrentVertexBuffersStatus[index] == enabled)
            {
                return;
            }

            _state.CurrentVertexBuffersStatus[index] = enabled;

            if (enabled)
            {
                GL.EnableVertexAttribArray(index);
            }
            else
            {
                GL.DisableVertexAttribArray(index);
            }
        }

        public void SetBlending(bool enabled)
        {
            if (enabled)
            {
                GL.Enable(EnableCap.Blend);
            }
            else
            {
                GL.Disable(EnableCap.Blend);
            }
        }

        public void SetBlendSrcFactors(GcmBlendFactor srcFactor, GcmBlendFactor srcAlphaFactor)
        {
            BlendingFactorSrc src = GetSrcBlendFactors(srcFactor);
            BlendingFactorSrc srcAlpha = GetSrcBlendFactors(srcAlphaFactor);

            _state.SrcFactor = src;
            _state.SrcAlphaFactor = srcAlpha;

            GL.BlendFuncSeparate(_state.SrcFactor, _state.DestFactor, _state.SrcAlphaFactor, _state.DestAlphaFactor);
        }

        public void SetBlendDestFactors(GcmBlendFactor destFactor, GcmBlendFactor destAlphaFactor)
        {
            BlendingFactorDest dest = GetDestBlendFactors(destFactor);
            BlendingFactorDest destAlpha = GetDestBlendFactors(destAlphaFactor);

            _state.DestFactor = dest;
            _state.DestAlphaFactor = destAlpha;

            GL.BlendFuncSeparate(_state.SrcFactor, _state.DestFactor, _state.SrcAlphaFactor, _state.DestAlphaFactor);
        }

        public void SetBlendEquation(GcmBlendEquation rgb, GcmBlendEquation alpha)
        {
            BlendEquationMode rgbMode = GetBlendEquationMode(rgb);
            BlendEquationMode alphaMode = GetBlendEquationMode(rgb);

            GL.BlendEquationSeparate(rgbMode, alphaMode);
        }

        public void SetDepthFunction(uint function)
        {
            GL.DepthFunc((DepthFunction)function);
        }

        public void SetDepthTest(bool enabled)
        {
            if (enabled)
            {
                GL.Enable(EnableCap.DepthTest);
            }
            else
            {
                GL.Disable(EnableCap.DepthTest);
            }
        }

        public void SetDepthMask(bool mask)
        {
            GL.DepthMask(mask);
        }

        public void SetScissorHorizontal(int x, int width)
        {
            _state.ScissorX = x;
            _state.ScissorWidth = width;
        }

        public void SetScissorVertical(int y, int height)
        {
            _state.ScissorY = y;
            _state.ScissorHeight = height;
        }

        public void IndexBatchDraw(GcmPrimitive mode, int count, GcmIndexArrayType indexArrayType, ReadOnlySpan<byte> indices)
        {
            DrawElementsType type = GetDrawElementsType(indexArrayType);
            PrimitiveType primitive = GetPrimitiveType(mode);

            // TODO: Cache the EBO
            GL.BindBuffer(BufferTarget.ElementArrayBuffer, _state.ElementBufferObject);
            GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Length, ref MemoryMarshal.GetReference(indices), BufferUsageHint.StreamDraw);

            GL.DrawElements(primitive, count, type, 0);
        }

        public void VertexBatchDraw(GcmPrimitive mode, int first, int count)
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
                // Update state
                GL.UseProgram(programHandle);
                _state.CurrentProgramHandle = programHandle;
                _state.CurrentVertexShaderHandle = vertexHandle;
                _state.CurrentFragmentShaderHandle = fragmentHandle;
            }
        }

        public ResourceBindResult TryUseProgram(ulong vertexChecksum, ulong fragmentChecksum)
        {
            if (!_cache.TryGetProgram((vertexChecksum, fragmentChecksum), out int programHandle))
            {
                return ResourceBindResult.NotFound;
            }

            if (_state.CurrentProgramHandle == programHandle)
            {
                return ResourceBindResult.AlreadyBound;
            }

            GL.UseProgram(programHandle);
            _state.CurrentProgramHandle = programHandle;

            return ResourceBindResult.Switched;
        }

        public (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) AreShadersCompiled(ulong vertexChecksum, ulong fragmentChecksum)
        {
            return (_cache.TryGetVertexProgram(vertexChecksum, out _), _cache.TryGetFragmentProgram(fragmentChecksum, out _));
        }

        public void CreateVertexBuffer(int location, RsxVertexBuffer vertexBuffer)
        {
            // Data is ready in the scratch buffer
            ReadOnlySpan<byte> vertexData = vertexBuffer.Data;
            int vertexBufferHandle = GL.GenBuffer();
            GL.BindBuffer(BufferTarget.ArrayBuffer, vertexBufferHandle);

            SetVertexAttributes(location, vertexBuffer);
            GL.BufferData(BufferTarget.ArrayBuffer, vertexData.Length, ref MemoryMarshal.GetReference(vertexData), BufferUsageHint.StreamDraw);

            // Add a cache entry
            _cache.AddVertexBuffer(vertexBuffer.CacheKey, vertexBufferHandle);

            // Update state
            _state.CurrentVertexBuffers[location] = vertexBufferHandle;
        }

        public ResourceBindResult TryBindVertexBuffer(int location, RsxVertexBuffer vertexBuffer)
        {
            if (!_cache.TryGetVertexBuffer(vertexBuffer.CacheKey, out int vertexBufferHandle))
            {
                return ResourceBindResult.NotFound;
            }

            if (_state.CurrentVertexBuffers[location] == vertexBufferHandle)
            {
                return ResourceBindResult.AlreadyBound;
            }

            GL.BindBuffer(BufferTarget.ArrayBuffer, vertexBufferHandle);
            SetVertexAttributes(location, vertexBuffer);
            _state.CurrentVertexBuffers[location] = vertexBufferHandle;

            return ResourceBindResult.Switched;
        }

        public void CreateTexture(int location, RsxTexture texture)
        {
            ReadOnlySpan<byte> data = texture.Data;

            // Create GL texture and bind it
            int textureHandle = GL.GenTexture(); 
            BindTexture(location, textureHandle, flip: 0);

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
            _cache.AddTexture(texture.CacheKey, textureHandle);

            // Update state
            _state.CurrentTextures[location] = textureHandle;
        }
        
        public ResourceBindResult TryBindTexture(int location, RsxTexture texture)
        {
            return texture.IsSurface ? TryBindSurface(location, texture) : TryBindRegularTexture(location, texture);
        }

        public bool AddressIsSurface(uint address) => _cache.TryGetSurface(address, out _);

        public void DrawFrame(uint displayBufferAddress, int width, int height, int pitch)
        {
            // Get the drawing surface
            if (!_cache.TryGetSurface(displayBufferAddress, out Surface surface))
            {
                Console.WriteLine($"[GLRenderer] No surface was created for display buffer: 0x{displayBufferAddress:X8}");
                return;
            }

            // Blit the display buffer into the screen
            // we can also draw a square instrad of GL.BlitFramebuffer

            GL.BindFramebuffer(FramebufferTarget.ReadFramebuffer, surface.FboHandle);
            GL.BindFramebuffer(FramebufferTarget.DrawFramebuffer, 0);
            SetScissorEnabled(false);

            // TODO: Handle Pitch

            GL.BlitFramebuffer(0, 0, width, height, 0, 0, width, height, ClearBufferMask.ColorBufferBit, BlitFramebufferFilter.Nearest);
            _gameWindow.SwapBuffers();
        }

        public void SetScissorEnabled(bool enabled)
        {
            if (enabled)
            {
                GL.Enable(EnableCap.ScissorTest);
                GL.Scissor(_state.ScissorX, _state.ScissorY, _state.ScissorWidth, _state.ScissorHeight);
            }
            else
            {
                GL.Disable(EnableCap.ScissorTest);
            }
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

        private void SetPixelStoreParameters(int swapBytes, int unpackRowLength)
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

        private ResourceBindResult TryBindRegularTexture(int location, RsxTexture texture)
        {
            if (!_cache.TryGetTexture(texture.CacheKey, out int textureHandle))
            {
                return ResourceBindResult.NotFound;
            }

            if (_state.CurrentTextures[location] == textureHandle)
            {
                return ResourceBindResult.AlreadyBound;
            }

            BindTexture(location, textureHandle, flip: 0);
            _state.CurrentTextures[location] = textureHandle;

            return ResourceBindResult.Switched;
        }

        private ResourceBindResult TryBindSurface(int location, RsxTexture texture)
        {
            if (!_cache.TryGetSurface(texture.Address, out Surface surface))
            {
                return ResourceBindResult.NotFound;
            }

            int textureHandle = surface.TextureHandle;

            if (_state.CurrentTextures[location] == textureHandle)
            {
                return ResourceBindResult.AlreadyBound;
            }

            BindTexture(location, textureHandle, flip: 1);
            _state.CurrentTextures[location] = textureHandle;

            return ResourceBindResult.Switched;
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