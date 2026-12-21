using OpenTK.Graphics.OpenGL4;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed class GLState
    {
        // Global GL state
        internal int FboTextureUnit { get; } = 20; // or anything more than 15

        // Handles for VAO / EBO / Depth texture
        internal int VertexArrayObject { get; set; }
        internal int ElementBufferObject { get; set; }
        internal int DepthTexture { get; set; }

        // Current shaders / program handles
        internal int DefaultGLProgram { get; set; }
        internal int CurrentProgramHandle { get; set; }
        internal int CurrentVertexShaderHandle { get; set; }
        internal int CurrentFragmentShaderHandle { get; set; }

        // Current bound vertex buffers / textures
        private InlineArray16<bool> _currentVertexBuffersStatus;
        private InlineArray16<int> _currentVertexBuffers;
        private InlineArray16<int> _currentTextures;
        internal Span<int> CurrentVertexBuffers => _currentVertexBuffers;
        internal Span<bool> CurrentVertexBuffersStatus => _currentVertexBuffersStatus;
        internal Span<int> CurrentTextures => _currentTextures;

        // Clear/Blend colors and mask
        private InlineArray4<bool> _colorMask;
        internal Span<bool> ColorMask => _colorMask;
        internal Vector4 ClearColor { get; set; } = new(0.0f, 0.0f, 0.0f, 1.0f);
        internal Vector4 BlendColor { get; set; } = new(0.0f, 0.0f, 0.0f, 1.0f);

        // Current blend factors
        internal BlendingFactorSrc SrcFactor { get; set; }
        internal BlendingFactorSrc SrcAlphaFactor { get; set; }
        internal BlendingFactorDest DestFactor { get; set; }
        internal BlendingFactorDest DestAlphaFactor { get; set; }

        // Scissor
        internal int ScissorX { get; set; }
        internal int ScissorY { get; set; }
        internal int ScissorWidth { get; set; }
        internal int ScissorHeight { get; set; }

        // Last framebuffer that was bound
        internal int LastBoundFbo { get; set; }

        // GLPixelStore parameters
        internal int UnpackSwapBytes { get; set; }
        internal int UnpackRowLength { get; set; }
    }
}
