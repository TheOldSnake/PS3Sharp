using System.Numerics;
using static PS3Sharp.Cell.Rsx.RsxConstants;
using static PS3Sharp.Renderers.IEmulatorRenderer;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        private const bool LogShaders = false;
        private const string LogShadersDirectory = @"shaders\";

        internal void BindSurfaceA()
        {
            // Bind Surface A
            uint surface_a_address = OffsetToAddress(CurrentState.SurfaceAOffset, (GcmLocation)(CurrentState.SurfaceALocation & 1));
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

        internal void SetupShaders()
        {
            // Calculate checksums 
            ulong vertexChecksum = _vertexShaderGenerator.CalculateChecksum();
            ulong fragmentChecksum = _fragmentShaderGenerator.CalculateChecksum();

            // Try to switch to this program
            ResourceBindResult result = Renderer.TryUseProgram(vertexChecksum, fragmentChecksum);

            // Update state
            CurrentState.ShaderProgramHasChanged = result != ResourceBindResult.AlreadyBound;

            // Return if found
            if (result != ResourceBindResult.NotFound)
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
            for (int location = 0; location < CurrentState.VertexBuffers.Length; location++)
            {
                RsxVertexBuffer vertexBuffer = CurrentState.VertexBuffers[location];

                // Check normal vertex binding 
                if (vertexBuffer.IsEnabled && vertexBuffer.NumberOfElements > 0)
                {
                    vertexBuffer.FetchVertexData(vertexCount, startOffset);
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
            for (int location = 0; location < CurrentState.Textures.Length; location++)
            {
                RsxTexture texture = CurrentState.Textures[location];

                if (!texture.IsEnabled)
                {
                    continue;
                }

                if (!texture.IsSurface)
                {
                    texture.FetchTextureData(_memoryManager);
                }

                if (Renderer.TryBindTexture(location, texture) == ResourceBindResult.NotFound)
                {
                    Renderer.CreateTexture(location, texture);
                }
            }
        }

        internal void SetVertexDataImmediate(int location, RsxVertexBuffer vertexBuffer, uint vertexCount)
        {
            throw new NotImplementedException("[RSX] TODO: VertexDataImmediate");
        }
    }
}