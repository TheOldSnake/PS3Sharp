using PS3Sharp.Common;
using System.Numerics;
using System.Runtime.CompilerServices;
using static PS3Sharp.Cell.Rsx.RsxState;
using static PS3Sharp.Renderers.IEmulatorRenderer;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal void BindSurfaceA()
        {
            // Bind Surface A
            uint surface_a_address = OffsetToAddress(CurrentState.SurfaceAOffset, CurrentState.SurfaceALocation & 1);
            GLRenderer.SetDrawingSurface(surface_a_address);
        }

        internal void SetupRenderer(uint vertexCount, uint startOffset = 0)
        {
            BindSurfaceA();

            SetupShaders();
            SetVertexData(vertexCount, startOffset);
            UploadConstants();

            //UploadViewportTransforms(); // todo

            UploadUniforms();
            UploadTextures();
        }

        internal void SetupRendererImmediateMode()
        {
            // Does not setup vao
            BindSurfaceA();

            SetupShaders();
            UploadConstants();

            //UploadViewportTransforms(); // todo

            UploadUniforms();
            UploadTextures();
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
            ProgramUseResult result = GLRenderer.TryUseProgram(vertexChecksum, fragmentChecksum);

            if (result == ProgramUseResult.AlreadyActive)
            {
                return;
            }

            CurrentState.ShaderProgramHasChanged = true;

            if (result == ProgramUseResult.Switched)
            {
                return;
            }

            // Program not found
            // Query the status of both shaders
            (bool isVertexShaderCompiled, bool isFragmentShaderCompiled) = GLRenderer.AreShadersCompiled(vertexChecksum, fragmentChecksum);

            if (!isVertexShaderCompiled)
            {
                string vertexSource = _vertexShaderGenerator.GenerateVertexShader();
                GLRenderer.CreateVertexProgram(vertexChecksum, vertexSource);
            }

            if (!isFragmentShaderCompiled)
            {
                string fragmentSource = _fragmentShaderGenerator.GenerateFragmentShader();
                GLRenderer.CreateFragmentProgram(fragmentChecksum, fragmentSource);
            }

            GLRenderer.CreateProgram(vertexChecksum, fragmentChecksum, useProgram: true);
        }

        internal void UploadConstants()
        {
            if (CurrentState.ConstantsDirty || CurrentState.ShaderProgramHasChanged)
            {
                GLRenderer.UploadConstant(CurrentState.Constants);
                CurrentState.ConstantsDirty = false;
            }
        }

        internal void UploadUniforms()
        {
            // Upload uniforms

            // uniforms needs to be uploaded again if new shaders use them,
            // we cannot assume that the game will always re upload them via NV308A_COLOR

            foreach (KeyValuePair<uint, Vector4> uniform_pair in CurrentState.AllUniforms)
            {
                uint address = uniform_pair.Key;
                if (_fragmentShaderGenerator.IsUniformInUse(address))
                {
                    Vector4 value = uniform_pair.Value;
                    string name = _fragmentShaderGenerator.AddressToUniform(address);
                    GLRenderer.UploadUniform4(name, value);
                }
            }
        }

        internal void UploadViewportTransforms()
        {
            if (CurrentState.SurfaceClipDirty)
            {
                GLRenderer.UploadUniform2I("surface_clip", CurrentState.SurfaceClip);
                CurrentState.SurfaceClipDirty = false;
            }

            if (CurrentState.ViewPortOffsetDirty)
            {
                GLRenderer.UploadUniform3("viewport_offset", CurrentState.ViewPortOffset.AsVector3());
                CurrentState.ViewPortOffsetDirty = false;
            }

            if (CurrentState.ViewPortScaleDirty)
            {
                GLRenderer.UploadUniform3("viewport_scale", CurrentState.ViewPortScale.AsVector3());
                CurrentState.ViewPortScaleDirty = false;
            }
        }

        internal (T, uint) SetupIndexList<T>(Queue<BigEndian<uint>> param) where T : unmanaged, INumber<T>
        {
            // TODO: Optimize this with scratch buffers and caches  

            // Build the index list from NV40TCL_VB_INDEX_BATCH_DRAW parameters
            List<T> indexList = new();
            T maxIndex = T.Zero;

            while (param.Count > 0)
            {
                uint info = param.Dequeue();
                uint startIndex = info & 0xFFFFFF;
                uint indicesCount = (info >> 24) + 1;

                T batchMax = FillIndexList<T>(indexList, CurrentState.IndexArray.BufferAddress, startIndex, indicesCount);

                if (batchMax > maxIndex)
                {
                    maxIndex = batchMax;
                }
            }

            GLRenderer.SetIndexList<T>(indexList);
            return (maxIndex, (uint)indexList.Count);
        }

        internal T FillIndexList<T>(List<T> indexList, uint elementBufferAddress, uint indexStart, uint indicesCount) where T : unmanaged, INumber<T>
        {
            uint sizeOfT = (uint)Unsafe.SizeOf<T>();
            T max = T.Zero;

            elementBufferAddress += (indexStart * sizeOfT);

            for (uint i = 0; i < indicesCount; i++)
            {
                uint address = elementBufferAddress + (i * sizeOfT);
                T data = _memoryManager.Read<BigEndian<T>>(address);
                indexList.Add(data);

                if (i == 0 || data > max)
                {
                    max = data;
                }
            }

            return max;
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
                    vertexBuffer.UpdateHashKey();
                }
            });

            for (int location = 0; location < CurrentState.VertexBuffers.Length; location++)
            {
                RsxVertexBuffer vertexBuffer = CurrentState.VertexBuffers[location];

                // Check normal vertex binding 
                if (vertexBuffer.IsEnabled && vertexBuffer.NumberOfElements > 0)
                {
                    GLRenderer.EnableAttrib(location);

                    if (!GLRenderer.TryBindVertexBuffer(location, vertexBuffer))
                    {
                        GLRenderer.CreateVertexBuffer(location, vertexBuffer);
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
                        GLRenderer.DisableAttrib(location);
                    }
                }
            }
        }

        internal void DrawArrays(uint vertexCount, uint first)
        {
            RsxPrimitive mode = CurrentState.BeginMode;
            switch (mode)
            {
                case RsxPrimitive.Points:
                case RsxPrimitive.Lines:
                case RsxPrimitive.LineLoop:
                case RsxPrimitive.LineStrip:
                case RsxPrimitive.Triangles:
                case RsxPrimitive.TriangleStrip:
                case RsxPrimitive.TriangleFan:
                    GLRenderer.DrawArrays(mode, (int)first, (int)vertexCount);
                    break;

                // For quads we need to use an index array since GL_QUADS is deprecated/removed
                case RsxPrimitive.Quads:
                    uint[] quad_indices = BuildQuadIndices(vertexCount / 4);
                    GLRenderer.SetIndexList<uint>(quad_indices);
                    GLRenderer.DrawElements(RsxPrimitive.Triangles, quad_indices.Length, RsxIndexArray.IndexArrayType.IndexArrayI32);
                    break;

                // TODO
                case RsxPrimitive.QuadStrip:
                case RsxPrimitive.Polygon:
                default:
                    throw new Exception($"RSX: Unhandled Draw Arrays begin mode: {mode}");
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

        internal uint[] BuildQuadIndices(uint quadCount)
        {
            uint[] indices = new uint[quadCount * 6];

            for (uint i = 0; i < quadCount; i++)
            {
                uint v = i * 4;     // first vertex of this quad
                uint idx = i * 6;   // first index slot

                indices[idx + 0] = v + 0;
                indices[idx + 1] = v + 1;
                indices[idx + 2] = v + 2;

                indices[idx + 3] = v + 2;
                indices[idx + 4] = v + 3;
                indices[idx + 5] = v + 0;
            }

            return indices;
        }

        //internal (BlendingFactorSrc, BlendingFactorSrc) GetSrcBlendFactors(uint value)
        //{
        //    uint src = value & 0xFFFF;
        //    uint alpha = (value >> 16) & 0xFFFF;

        //    if (!RsxState.BlendSrcFactors.TryGetValue(src, out BlendingFactorSrc srcFactor))
        //    {
        //        throw new NotSupportedException($"Unknown src blend factor: 0x{value:X8}");
        //    }

        //    if (!RsxState.BlendSrcFactors.TryGetValue(alpha, out BlendingFactorSrc alphaFactor))
        //    {
        //        throw new NotSupportedException($"Unknown alpha blend factor: 0x{value:X8}");
        //    }

        //    return (srcFactor, alphaFactor);
        //}

        //internal (BlendingFactorDest, BlendingFactorDest) GetDestBlendFactors(uint value)
        //{
        //    uint src = value & 0xFFFF;
        //    uint alpha = (value >> 16) & 0xFFFF;

        //    if (!RsxState.BlendDestFactors.TryGetValue(src, out BlendingFactorDest srcFactor))
        //    {
        //        throw new NotSupportedException($"Unknown src blend factor: 0x{value:X8}");
        //    }

        //    if (!RsxState.BlendDestFactors.TryGetValue(alpha, out BlendingFactorDest alphaFactor))
        //    {
        //        throw new NotSupportedException($"Unknown alpha blend factor: 0x{value:X8}");
        //    }

        //    return (srcFactor, alphaFactor);
        //}

        //internal (BlendEquationMode, BlendEquationMode) GetBlendEquation(uint value)
        //{
        //    uint rgb = value & 0xFFFF;
        //    uint alpha = (value >> 16) & 0xFFFF;

        //    if (!RsxState.BlendEquationModes.TryGetValue(rgb, out BlendEquationMode rgbMode))
        //    {
        //        throw new NotSupportedException($"Unknown rgb blend equation: 0x{value:X8}");
        //    }

        //    if (!RsxState.BlendEquationModes.TryGetValue(alpha, out BlendEquationMode alphaMode))
        //    {
        //        throw new NotSupportedException($"Unknown alpha blend equation: 0x{value:X8}");
        //    }

        //    return (rgbMode, alphaMode);
        //}


        internal void UploadTextures()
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
                texture.UpdateHashKey();
            });

            for (int location = 0; location < CurrentState.Textures.Length; location++)
            {
                RsxTexture texture = CurrentState.Textures[location];

                if (!texture.IsEnabled)
                {
                    continue;
                }

                if (!GLRenderer.TryBindTexture(location, texture))
                {
                    GLRenderer.CreateTexture(location, texture);
                }
            }
        }
    }
}
