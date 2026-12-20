using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader
{
    internal sealed partial class VertexShaderGenerator
    {
        // Based on nv40_vertprog.h in PSL1GHT

        [StructLayout(LayoutKind.Sequential)]
        internal readonly struct VertexInstruction
        {
            internal int Raw0 { get; init; }
            internal int Raw1 { get; init; }
            internal int Raw2 { get; init; }
            internal int Raw3 { get; init; }

            // Raw 0

            // Dest swizzle
            internal readonly int AddrRegSwizzle => Raw0 & 0x3;

            // Condition register swizzle
            internal readonly int CondSwizzleW => (Raw0 >> 02) & 0x3;
            internal readonly int CondSwizzleZ => (Raw0 >> 04) & 0x3;
            internal readonly int CondSwizzleY => (Raw0 >> 06) & 0x3;
            internal readonly int CondSwizzleX => (Raw0 >> 08) & 0x3;
            internal readonly int Cond => (Raw0 >> 10) & 0x7;                // condition type (lessThan, greaterThan, etc..) 
            internal readonly bool CondEnabled => ((Raw0 >> 13) & 1) != 0;   // if enabled assign conditionally

            internal readonly int VecDestTemp => (Raw0 >> 15) & 0x3F;
            internal readonly bool Src0Abs => ((Raw0 >> 21) & 1) != 0;
            internal readonly bool Src1Abs => ((Raw0 >> 22) & 1) != 0;
            internal readonly bool Src2Abs => ((Raw0 >> 23) & 1) != 0;
            internal readonly int AddrRegSel => (Raw0 >> 24) & 0x1;        // addr0 / addr1 selector
            internal readonly int CondRegSel => (Raw0 >> 25) & 0x1;        // cc0 / cc1 selector
            internal readonly bool Saturate => ((Raw0 >> 26) & 1) != 0;
            internal readonly bool IsVectorResult => ((Raw0 >> 30) & 1) != 0;

            // Raw 1
            internal readonly int Src0Hi => Raw1 & 0xFF;
            internal readonly int VectorOp => (Raw1 >> 22) & 0x1F;
            internal readonly int ScalarOp => (Raw1 >> 27) & 0x1F;
            internal readonly int ConstSrc => (Raw1 >> 12) & 0x3FF;
            internal readonly int InputSrc => (Raw1 >> 08) & 0xF;         // Index into InputNames array

            // Raw 2
            internal readonly int Src2Hi => Raw2 & 0x3F;
            internal readonly int Src1Raw => (Raw2 >> 6) & 0x1FFFF;
            internal readonly int Src0Lo => (Raw2 >> 23) & 0x1FF;

            // Raw 3
            internal readonly bool End => (Raw3 & 1) != 0;              // End of shader program
            internal readonly bool IsIndexedConst => ((Raw3 >> 1) & 1) != 0;
            internal readonly int Dest => (Raw3 >> 2) & 0x1F;
            internal readonly int ScaDestTemp => (Raw3 >> 7) & 0x3F;
            internal readonly bool WVecMask => ((Raw3 >> 13) & 1) != 0;
            internal readonly bool ZVecMask => ((Raw3 >> 14) & 1) != 0;
            internal readonly bool YVecMask => ((Raw3 >> 15) & 1) != 0;
            internal readonly bool XVecMask => ((Raw3 >> 16) & 1) != 0;
            internal readonly bool WScaMask => ((Raw3 >> 17) & 1) != 0;
            internal readonly bool ZScaMask => ((Raw3 >> 18) & 1) != 0;
            internal readonly bool YScaMask => ((Raw3 >> 19) & 1) != 0;
            internal readonly bool XScaMask => ((Raw3 >> 20) & 1) != 0;

            internal readonly int Src2Lo => (Raw3 >> 21) & 0x7FF;

            internal readonly int Src0Raw => Src0Lo | (Src0Hi << 9);
            internal readonly int Src2Raw => Src2Lo | (Src2Hi << 11);

            // SRC 
            internal Src Src0 => new() { Raw = Src0Raw };
            internal Src Src1 => new() { Raw = Src1Raw };
            internal Src Src2 => new() { Raw = Src2Raw };

            [StructLayout(LayoutKind.Sequential)]
            internal readonly struct Src
            {
                internal int Raw { get; init; }
                internal readonly int Type => Raw & 0x3;
                internal readonly int TempID => (Raw >> 2) & 0x1F;

                //Source swizzle
                internal readonly int SrcSwizzleW => (Raw >> 08) & 0x3;
                internal readonly int SrcSwizzleZ => (Raw >> 10) & 0x3;
                internal readonly int SrcSwizzleY => (Raw >> 12) & 0x3;
                internal readonly int SrcSwizzleX => (Raw >> 14) & 0x3;
                internal readonly bool Negate => ((Raw >> 16) & 1) != 0;
            }

            internal readonly Src GetSrc(int src)
            {
                return src switch
                {
                    0 => Src0,
                    1 => Src1,
                    2 => Src2,
                    _ => throw new Exception($"[VertexShaderGenerator] Invalid source = {src}"),
                };
            }

            internal bool IsSrcAbsolute(int src)
            {
                return src switch
                {
                    0 => Src0Abs,
                    1 => Src1Abs,
                    2 => Src2Abs,
                    _ => throw new Exception($"[FragmentShaderGenerator] Invalid source = {src}"),
                };
            }

            internal bool IsDestAddressReg()
            {
                return VectorOp == NvfxVpInstVecOpArl;
            }

            internal bool IsDestGlobalOutput(bool isScalar)
            {
                return isScalar ? !IsVectorResult : IsVectorResult;
            }

            internal int GetTempRegIndex(bool isScalar)
            {
                return isScalar ? ScaDestTemp : VecDestTemp;
            }

            internal (bool, bool, bool, bool) GetMasks(bool isScalar)
            {
                if (isScalar)
                {
                    return (XScaMask, YScaMask, ZScaMask, WScaMask);
                }
                else
                {
                    return (XVecMask, YVecMask, ZVecMask, WVecMask);
                }
            }
        }

        internal static readonly ImmutableArray<string> InputNames =
        [
            "vs_pos",
            "vs_weight",
            "vs_normal",
            "vs_diff_color",
            "vs_spec_color",
            "vs_fog",
            "vs_point_size",
            "vs_unk7",
            "vs_tex0",
            "vs_tex1",
            "vs_tex2",
            "vs_tex3",
            "vs_tex4",
            "vs_tex5",
            "vs_tex6",
            "vs_tex7"
        ];

        internal static readonly ImmutableArray<string> OutputNames = 
        [
            "fs_wpos",
            "fs_col0",
            "fs_col1",
            "fs_bfc0",
            "fs_bfc1",
            "fs_fog",
            "fs_point_size",
            "fs_tex0",
            "fs_tex1",
            "fs_tex2",
            "fs_tex3",
            "fs_tex4",
            "fs_tex5",
            "fs_tex6",
            "fs_tex7",
            "fs_unk15"
        ];


        // Scalar Opcodes
        internal const int NvfxVpInstScaOpNop = 0x00;
        internal const int NvfxVpInstScaOpMov = 0x01;
        internal const int NvfxVpInstScaOpRcp = 0x02;
        internal const int NvfxVpInstScaOpRcc = 0x03;
        internal const int NvfxVpInstScaOpRsq = 0x04;
        internal const int NvfxVpInstScaOpExp = 0x05;
        internal const int NvfxVpInstScaOpLog = 0x06;
        internal const int NvfxVpInstScaOpLit = 0x07;
        internal const int NvfxVpInstScaOpBra = 0x09;
        internal const int NvfxVpInstScaOpCal = 0x0B;
        internal const int NvfxVpInstScaOpRet = 0x0C;
        internal const int NvfxVpInstScaOpLg2 = 0x0D;
        internal const int NvfxVpInstScaOpEx2 = 0x0E;
        internal const int NvfxVpInstScaOpSin = 0x0F;
        internal const int NvfxVpInstScaOpCos = 0x10;

        internal const int Nv40VpInstScaOpPusha = 0x13;
        internal const int Nv40VpInstScaOpPopa = 0x14;

        // Vector Opcodes
        internal const int NvfxVpInstVecOpNop = 0x00;
        internal const int NvfxVpInstVecOpMov = 0x01;
        internal const int NvfxVpInstVecOpMul = 0x02;
        internal const int NvfxVpInstVecOpAdd = 0x03;
        internal const int NvfxVpInstVecOpMad = 0x04;
        internal const int NvfxVpInstVecOpDp3 = 0x05;
        internal const int NvfxVpInstVecOpDph = 0x06;
        internal const int NvfxVpInstVecOpDp4 = 0x07;
        internal const int NvfxVpInstVecOpDst = 0x08;
        internal const int NvfxVpInstVecOpMin = 0x09;
        internal const int NvfxVpInstVecOpMax = 0x0A;
        internal const int NvfxVpInstVecOpSlt = 0x0B;
        internal const int NvfxVpInstVecOpSge = 0x0C;
        internal const int NvfxVpInstVecOpArl = 0x0D; // Load to address register
        internal const int NvfxVpInstVecOpFrc = 0x0E;
        internal const int NvfxVpInstVecOpFlr = 0x0F;
        internal const int NvfxVpInstVecOpSeq = 0x10;
        internal const int NvfxVpInstVecOpSfl = 0x11;
        internal const int NvfxVpInstVecOpSgt = 0x12;
        internal const int NvfxVpInstVecOpSle = 0x13;
        internal const int NvfxVpInstVecOpSne = 0x14;
        internal const int NvfxVpInstVecOpStr = 0x15;
        internal const int NvfxVpInstVecOpSsg = 0x16;
        internal const int NvfxVpInstVecOpArr = 0x17;
        internal const int NvfxVpInstVecOpAra = 0x18;
    }
}
