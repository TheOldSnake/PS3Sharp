using System;
using System.Collections.Generic;
using System.Text;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators.FragmentShader
{
    internal sealed partial class FragmentShaderGenerator
    {
        private static readonly string _fragmentProgramBase = """
            #version 460        

            // Output color
            layout(location = 0) out vec4 out_col0;

            // Inputs
            in vec4 fs_wpos;
            in vec4 fs_col0;
            in vec4 fs_col1;
            in vec4 fs_fog;
            in vec4 fs_tex0;
            in vec4 fs_tex1;
            in vec4 fs_tex2;
            in vec4 fs_tex3;
            in vec4 fs_tex4;
            in vec4 fs_tex5;
            in vec4 fs_tex6;
            in vec4 fs_tex7;
            in vec4 fs_tex8;
            in vec4 fs_tex9;
            in vec4 fs_ssa;
            in vec4 fs_bfc0;
            in vec4 fs_bfc1;
            in vec4 fs_point_size;
            in vec4 fs_unk15;

            // Condition registers
            vec4 cc0;
            vec4 cc1;

            // Outputs 
            vec4 r0 = vec4(0.0f);  // -> out_col0
            vec4 r1 = vec4(0.0f);  // unused
            vec4 r2 = vec4(0.0f);  // unused
            vec4 r3 = vec4(0.0f);  // unused
            vec4 r4 = vec4(0.0f);  // unused

            // Dummy output
            vec4 dummy;

            // Texture samplers
            uniform sampler2D u_tex0;
            uniform sampler2D u_tex1;
            uniform sampler2D u_tex2;
            uniform sampler2D u_tex3;
            uniform sampler2D u_tex4;
            uniform sampler2D u_tex5;
            uniform sampler2D u_tex6;
            uniform sampler2D u_tex7;
            uniform sampler2D u_tex8;
            uniform sampler2D u_tex9;
            uniform sampler2D u_tex10;
            uniform sampler2D u_tex11;
            uniform sampler2D u_tex12;
            uniform sampler2D u_tex13;
            uniform sampler2D u_tex14;
            uniform sampler2D u_tex15;

            // Sampler flip flags
            uniform bool u_flip_tex_flags[16];

            // Helpers
            const float FLOAT16_MAX = 65504.0;

            vec4 clampToFloat16(vec4 v) {
                return clamp(v, -FLOAT16_MAX, FLOAT16_MAX);
            }

            vec3 normalize3(vec3 x) {
                return length(x) > 0? normalize(x) : x;
            }

            vec2 getTexCoords(int textureIndex, vec2 originalCoords){
                bool flip = u_flip_tex_flags[textureIndex];
                float x = originalCoords.x;            
                float y = flip ? (1.0f - originalCoords.y) : originalCoords.y;
                return vec2(x, y);
            }
            
            """;

        private static readonly string _fragmentProgramEnd = """        
            void main() {
                main_cg();
                out_col0 = r0;
            }      

            """;
    }
}
