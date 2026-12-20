namespace PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader
{
    internal sealed partial class VertexShaderGenerator
    {
        private static readonly string _vertexProgramBase = """
            #version 460        

            // Temporary registers
            vec4 r[32];         

            // Constants
            uniform vec4 c[468];

            // Condition Registers
            vec4 cc0;
            vec4 cc1;

            // Index registers
            ivec4 addr0;
            ivec4 addr1;

            // Scale matrix  (TODO)
            // uniform vec4 scale = vec4(1.0f, 1.0f, 1.0f, 1.0f);    

            // Offset matrix (TODO)
            // uniform vec4 offset = vec4(0.0f, 0.0f, 0.0f, 0.0f);  

            // Viewport transformation (TODO)
            uniform ivec2 surface_clip;
            uniform vec3 viewport_offset;
            uniform vec3 viewport_scale;

            // Inputs
            layout(location = 0) in vec4 vs_pos;
            layout(location = 1) in vec4 vs_weight;
            layout(location = 2) in vec4 vs_normal;
            layout(location = 3) in vec4 vs_diff_color;
            layout(location = 4) in vec4 vs_spec_color;
            layout(location = 5) in vec4 vs_fog;
            layout(location = 6) in vec4 vs_point_size;
            layout(location = 7) in vec4 vs_unk7;
            layout(location = 8) in vec4 vs_tex0;
            layout(location = 9) in vec4 vs_tex1;
            layout(location = 10) in vec4 vs_tex2;
            layout(location = 11) in vec4 vs_tex3;
            layout(location = 12) in vec4 vs_tex4;
            layout(location = 13) in vec4 vs_tex5;
            layout(location = 14) in vec4 vs_tex6;
            layout(location = 15) in vec4 vs_tex7;

            // Outputs
            out vec4 fs_wpos;       // dst_reg0
            out vec4 fs_col0;       // dst_reg1
            out vec4 fs_col1;       // dst_reg2
            out vec4 fs_bfc0;       // dst_reg3
            out vec4 fs_bfc1;       // dst_reg4
            out vec4 fs_fog;        // dst_reg5
            out vec4 fs_point_size; // dst_reg6
            out vec4 fs_tex0;       // dst_reg7
            out vec4 fs_tex1;       // dst_reg8
            out vec4 fs_tex2;       // dst_reg9
            out vec4 fs_tex3;       // dst_reg10
            out vec4 fs_tex4;       // dst_reg11
            out vec4 fs_tex5;       // dst_reg12
            out vec4 fs_tex6;       // dst_reg13
            out vec4 fs_tex7;       // dst_reg14
            out vec4 fs_tex8;       // dst_reg15
            out vec4 fs_tex9;       // dst_reg16
            out vec4 fs_ssa;        // dst_reg17
            out vec4 fs_unk15;      // dst_reg18
            """;

        private static readonly string _vertexProgramEnd = """
            void main(){
                main_cg();
                gl_Position = fs_wpos; // Output position
            }
            """;
    }
}
