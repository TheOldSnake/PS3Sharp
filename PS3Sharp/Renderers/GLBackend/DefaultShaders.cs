namespace PS3Sharp.Renderers.GLBackend
{
    internal static class DefaultShaders
    {
        // Default shaders that sample a given texture and draw it on screen - unused -
        internal const string DefaultVertexShader = @"
            #version 460
            out vec2 uv;

            const vec2 positions[4] = vec2[](
                vec2(-1.0, -1.0),
                vec2( 1.0, -1.0),
                vec2(-1.0,  1.0),
                vec2( 1.0,  1.0)
            );

            const vec2 texcoords[4] = vec2[](
                vec2(0.0, 0.0),
                vec2(1.0, 0.0),
                vec2(0.0, 1.0),
                vec2(1.0, 1.0)
            );

            void main() {
                gl_Position = vec4(positions[gl_VertexID], 0.0, 1.0);
                uv = texcoords[gl_VertexID];
            }";

        internal const string DefaultFragmentShader = @"
            #version 460

            in vec2 uv;
            uniform sampler2D sourceTexture;
            out vec4 FragColor;

            void main() {
                FragColor = texture(sourceTexture, uv);
            }";
    }
}
