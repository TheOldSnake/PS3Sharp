using System.Numerics;
using static PS3Sharp.Renderers.IEmulatorRenderer;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal void BindSurfaceA()
        {
            // Bind Surface A
            uint surface_a_address = OffsetToAddress(CurrentState.SurfaceAOffset, CurrentState.SurfaceALocation & 1);
            Renderer.SetDrawingSurface(surface_a_address);
        }

        internal void SetupRenderer(uint vertexCount, uint startOffset = 0)
        {
            BindSurfaceA();

            SetupShaders();
            SetVertexData(vertexCount, startOffset);
            SetVertexConstants();

            //SetViewportTransforms(); // todo

            SetFragmentConstants();
            SetTextures();
        }

        internal void SetupRendererImmediateMode()
        {
            // Does not setup vao
            BindSurfaceA();

            SetupShaders();
            SetVertexConstants();

            //SetViewportTransforms(); // todo

            SetFragmentConstants();
            SetTextures();
        }

        // Temporary
        private const bool LogShaders = false;
        private const string LogShadersDirectory = @"shaders\";
        private static int VertexShadersCount = 0;
        private static int FragmentShadersCount = 0;

        internal void SetupShaders()
        {
            ulong vertexChecksum = 0;
            ulong fragmentChecksum = 0;

            // Calculate checksums in parallel 
            Parallel.For(0, 2, i =>
            {
                if (i == 0)
                {
                    vertexChecksum = _vertexShaderGenerator.CalculateChecksum();
                }
                else
                {
                    fragmentChecksum = _fragmentShaderGenerator.CalculateChecksum();
                }
            });

            // Try to switch to this program
            ResourceBindResult result = Renderer.TryUseProgram(vertexChecksum, fragmentChecksum);

            if (result == ResourceBindResult.AlreadyBound)
            {
                return;
            }

            CurrentState.ShaderProgramHasChanged = true;

            if (result == ResourceBindResult.Switched)
            {
                return;
            }

            // Program not found
            // Query the status of both shaders
            (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) = Renderer.AreShadersCompiled(vertexChecksum, fragmentChecksum);

            if (!isVertexShaderCompiled)
            {
                string vertexSource = _vertexShaderGenerator.GenerateVertexShader();
                Renderer.CreateVertexProgram(vertexChecksum, vertexSource);
            }

            if (!isFragmentShaderCompiled)
            {
                string fragmentSource = _fragmentShaderGenerator.GenerateFragmentShader();
                Renderer.CreateFragmentProgram(fragmentChecksum, fragmentSource);
            }

            Renderer.CreateProgram(vertexChecksum, fragmentChecksum, useProgram: true);
        }

        internal void SetVertexConstants()
        {
            if (CurrentState.ConstantsDirty || CurrentState.ShaderProgramHasChanged)
            {
                Renderer.SetVertexConstants(CurrentState.Constants);
                CurrentState.ConstantsDirty = false;
            }
        }

        internal void SetFragmentConstants()
        {
            // Uniforms/Constants needs to be uploaded again if new shaders use them,
            // we cannot assume that the game will always re upload them via NV308A_COLOR

            foreach (KeyValuePair<uint, Vector4> uniform in CurrentState.AllUniforms)
            {
                uint address = uniform.Key;
                if (_fragmentShaderGenerator.IsUniformInUse(address))
                {
                    Vector4 value = uniform.Value;
                    Renderer.SetFragmentConstant(address, value);
                }
            }
        }

        internal void SetViewportTransforms()
        {
            if (CurrentState.SurfaceClipDirty)
            {
                // TODO
                CurrentState.SurfaceClipDirty = false;
            }

            if (CurrentState.ViewPortOffsetDirty)
            {
                // TODO
                CurrentState.ViewPortOffsetDirty = false;
            }

            if (CurrentState.ViewPortScaleDirty)
            {
                // TODO
                CurrentState.ViewPortScaleDirty = false;
            }
        }

        internal void SetVertexData(uint vertexCount, uint startOffset)
        {
            // Fetch vertex buffers from memory in parallel
            Parallel.For(0, CurrentState.VertexBuffers.Length, location =>
            {
                RsxVertexBuffer vertexBuffer = CurrentState.VertexBuffers[location];
                if (vertexBuffer.IsEnabled && vertexBuffer.NumberOfElements > 0)
                {
                    vertexBuffer.FetchVertexData(vertexCount, startOffset);
                }
            });

            for (int location = 0; location < CurrentState.VertexBuffers.Length; location++)
            {
                RsxVertexBuffer vertexBuffer = CurrentState.VertexBuffers[location];

                // Check normal vertex binding 
                if (vertexBuffer.IsEnabled && vertexBuffer.NumberOfElements > 0)
                {
                    Renderer.SetVertexBufferEnabled(location, true);

                    if (Renderer.TryBindVertexBuffer(location, vertexBuffer) == ResourceBindResult.NotFound)
                    {
                        Renderer.CreateVertexBuffer(location, vertexBuffer);
                    }
                }
                else
                {
                    // Check if there is any immediate data that was pushed - we only do floats currently 
                    // This is supposed to be used for Begin/End blocks

                    if (vertexBuffer.HasImmediateData && CurrentState.Begin)
                    {
                        // TODO handle caching here somehow
                        SetVertexDataImmediate(location, vertexBuffer, vertexCount);
                    }
                    else
                    {
                        Renderer.SetVertexBufferEnabled(location, false);
                    }
                }
            }
        }

        internal void SetTextures()
        {
            // Fetch the data and compute hashes in parallel
            Parallel.For(0, CurrentState.Textures.Length, location =>
            {
                RsxTexture texture = CurrentState.Textures[location];

                // Ignore disabled textures as well as render surfaces
                if (!texture.IsEnabled || texture.IsSurface)
                {
                    return;
                }

                texture.FetchTextureData(_memoryManager);
            });

            for (int location = 0; location < CurrentState.Textures.Length; location++)
            {
                RsxTexture texture = CurrentState.Textures[location];

                if (!texture.IsEnabled)
                {
                    continue;
                }

                if (Renderer.TryBindTexture(location, texture) == ResourceBindResult.NotFound)
                {
                    Renderer.CreateTexture(location, texture);
                }
            }
        }

        internal void SetVertexDataImmediate(int location, RsxVertexBuffer vertexBuffer, uint vertexCount)
        {
            // This is very slow and hacky

            throw new NotImplementedException("[RSX] TODO: VertexDataImmediate");

            Span<float> immFinal;

            int totalNeededFloats = (int)(vertexBuffer.NumberOfElements * vertexCount);
            Span<float> imm = vertexBuffer.ImmediateDataSpan;

            // We should check NV40TCL_DIVIDER_FREQUENCY_OP or the vertex attributes and handle this

            if (totalNeededFloats > imm.Length)
            {
                immFinal = new float[vertexCount * vertexBuffer.NumberOfElements];

                for (int i = 0; i < immFinal.Length; i++)
                {
                    immFinal[i] = imm[(int)(i % imm.Length)];
                }

            }
            else
            {
                immFinal = imm;
            }

            //int handle = GLRenderer.CreateGLVertexBuffer();
            //GLRenderer.BindBuffer(handle);
            //GLRenderer.SetVertexAttrib(location, (int)vertexBuffer.NumberOfElements, vertexBuffer.AttribType, vertexBuffer.IsNormalized);
            //GLRenderer.UploadBuffer<float>(immFinal);
        }
    }
}
