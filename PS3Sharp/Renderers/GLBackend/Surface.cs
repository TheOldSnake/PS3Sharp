namespace PS3Sharp.Renderers.GLBackend
{
    internal sealed partial class GLRenderer
    {
        internal readonly struct Surface 
        {
            internal int FboHandle { get; }
            internal int TextureHandle { get; }
            
            internal Surface(int fbo, int texture)
            {
                FboHandle = fbo;
                TextureHandle = texture;
            }
        }
    }
}