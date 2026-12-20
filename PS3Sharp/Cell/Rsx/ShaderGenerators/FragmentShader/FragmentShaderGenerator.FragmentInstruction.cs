using System.Collections.Immutable;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators.FragmentShader
{
    internal sealed partial class FragmentShaderGenerator
    {
        // Based on nvfx_shader.h in PSL1GHT

        [StructLayout(LayoutKind.Sequential)]
        internal readonly struct FragmentInstruction
        {
            internal readonly int OpDestRaw { get; init; }
            internal readonly int Src0Raw { get; init; }
            internal readonly int Src1Raw { get; init; }
            internal readonly int Src2Raw { get; init; }

            // OPDEST
            internal readonly bool ProgramEnd => (OpDestRaw & 1) != 0;
            internal readonly int DestinationIndex => (OpDestRaw >> 1) & 0x3F;

            internal readonly bool IsDestinationFp16 => ((OpDestRaw >> 7) & 1) != 0;
            internal readonly bool SetCC => ((OpDestRaw >> 8) & 1) != 0;
            internal readonly bool XMask => ((OpDestRaw >> 9) & 1) != 0;
            internal readonly bool YMask => ((OpDestRaw >> 10) & 1) != 0;
            internal readonly bool ZMask => ((OpDestRaw >> 11) & 1) != 0;
            internal readonly bool WMask => ((OpDestRaw >> 12) & 1) != 0;
            internal readonly int SourceIndex => (OpDestRaw >> 13) & 0xF;  // Index into InputNames array
            internal readonly int TextureIndex => (OpDestRaw >> 17) & 0xF; // sampler number
            internal readonly int Opcode => (OpDestRaw >> 24) & 0x3F;
            internal readonly bool NoDest => ((OpDestRaw >> 30) & 1) != 0;
            internal readonly bool Saturate => ((OpDestRaw >> 31) & 1) != 0;

            // SRC common 
            internal Src Src0 => new() { Raw = Src0Raw };
            internal Src Src1 => new() { Raw = Src1Raw };
            internal Src Src2 => new() { Raw = Src2Raw };

            internal readonly struct Src
            {
                // Bits 0-17
                internal readonly int Raw { get; init; }
                internal readonly int Type => (Raw & 0x3);
                internal readonly int TempIndex => (Raw >> 2) & 0x3F;
                internal readonly bool IsFp16 => ((Raw >> 8) & 1) != 0;
                internal readonly int SwizzleX => (Raw >> 9) & 0x3;
                internal readonly int SwizzleY => (Raw >> 11) & 0x3;
                internal readonly int SwizzleZ => (Raw >> 13) & 0x3;
                internal readonly int SwizzleW => (Raw >> 15) & 0x3;
                internal readonly bool Negate => ((Raw >> 17) & 1) != 0;
            }

            // TODO: Special bits in each source 

            internal readonly bool ExecuteIfLess => ((Src0Raw >> 18) & 1) != 0;
            internal readonly bool ExecuteIfEqual => ((Src0Raw >> 19) & 1) != 0;
            internal readonly bool ExecuteIfGreater => ((Src0Raw >> 20) & 1) != 0;
            internal readonly bool IsConditional => !ExecuteIfLess || !ExecuteIfEqual || !ExecuteIfGreater;
            internal readonly int CCSwizzleX => (Src0Raw >> 21) & 0x3;
            internal readonly int CCSwizzleY => (Src0Raw >> 23) & 0x3;
            internal readonly int CCSwizzleZ => (Src0Raw >> 25) & 0x3;
            internal readonly int CCSwizzleW => (Src0Raw >> 27) & 0x3;
            internal readonly bool Src0Abs => ((Src0Raw >> 29) & 1) != 0;
            internal readonly int CCIndex => ((Src0Raw >> 31) & 1); // In PSL1GHT this was stated to be "always 0"

            internal readonly bool Src1Abs => ((Src1Raw >> 18) & 1) != 0;

            // This scale if for the destination despite being in "SRC1"
            internal readonly int Scale => (Src1Raw >> 28) & 0x7; // (0 = 1x, 1 = 2x, 2 = 4x, 3 = 8x, 4 = ???, 5, = 1/2, 6 = 1/4, 7 = 1/8)

            internal readonly bool Src2Abs => ((Src2Raw >> 18) & 1) != 0;
            internal readonly bool PerspectiveCorrection => ((Src2Raw >> 31) & 1) != 0;

            internal readonly bool HasImmediateSrc => Src0.Type == 2 || Src1.Type == 2 || Src2.Type == 2;

            internal Vector4 AsVector4()
            {
                // Re-interpret the instruction raw data as a vector
                Vector4 vector = new()
                {
                    X = Unsafe.BitCast<int, float>(OpDestRaw),
                    Y = Unsafe.BitCast<int, float>(Src0Raw),
                    Z = Unsafe.BitCast<int, float>(Src1Raw),
                    W = Unsafe.BitCast<int, float>(Src2Raw),
                };

                return vector;
            }

            internal Src GetSrc(int src)
            {
                return src switch
                {
                    0 => Src0,
                    1 => Src1,
                    2 => Src2,
                    _ => throw new Exception($"[FragmentShaderGenerator] Invalid source = {src}"),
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

            internal int GetDestinationChannelsCount()
            {
                int count = 0;

                if (XMask)
                {
                    count++;
                }

                if (YMask)
                {
                    count++;
                }

                if (ZMask)
                {
                    count++;
                }

                if (WMask)
                {
                    count++;
                }

                return count;
            }
        }

        internal static readonly ImmutableArray<string> InputNames = 
        [
            "fs_wpos",
            "fs_col0",
            "fs_col1",
            "fs_fog",
            "fs_tex0",
            "fs_tex1",
            "fs_tex2",
            "fs_tex3",
            "fs_tex4",
            "fs_tex5",
            "fs_tex6",
            "fs_tex7",
            "fs_tex8",
            "fs_tex9",
            "fs_ssa"
        ];

        /* NV30/NV40 fragment program opcodes */
        internal const int NvfxFpOpOpcodeNop = 0x00;
        internal const int NvfxFpOpOpcodeMov = 0x01;
        internal const int NvfxFpOpOpcodeMul = 0x02;
        internal const int NvfxFpOpOpcodeAdd = 0x03;
        internal const int NvfxFpOpOpcodeMad = 0x04;
        internal const int NvfxFpOpOpcodeDp3 = 0x05;
        internal const int NvfxFpOpOpcodeDp4 = 0x06;
        internal const int NvfxFpOpOpcodeDst = 0x07;
        internal const int NvfxFpOpOpcodeMin = 0x08;
        internal const int NvfxFpOpOpcodeMax = 0x09;
        internal const int NvfxFpOpOpcodeSlt = 0x0A;
        internal const int NvfxFpOpOpcodeSge = 0x0B;
        internal const int NvfxFpOpOpcodeSle = 0x0C;
        internal const int NvfxFpOpOpcodeSgt = 0x0D;
        internal const int NvfxFpOpOpcodeSne = 0x0E;
        internal const int NvfxFpOpOpcodeSeq = 0x0F;
        internal const int NvfxFpOpOpcodeFrc = 0x10;
        internal const int NvfxFpOpOpcodeFlr = 0x11;
        internal const int NvfxFpOpOpcodeKil = 0x12;
        internal const int NvfxFpOpOpcodePk4b = 0x13;
        internal const int NvfxFpOpOpcodeUp4b = 0x14;
        internal const int NvfxFpOpOpcodeDdx = 0x15; /* can only write XY */
        internal const int NvfxFpOpOpcodeDdy = 0x16; /* can only write XY */
        internal const int NvfxFpOpOpcodeTex = 0x17;
        internal const int NvfxFpOpOpcodeTxp = 0x18;
        internal const int NvfxFpOpOpcodeTxd = 0x19;
        internal const int NvfxFpOpOpcodeRcp = 0x1A;
        internal const int NvfxFpOpOpcodeRsq = 0x1B;
        internal const int NvfxFpOpOpcodeEx2 = 0x1C;
        internal const int NvfxFpOpOpcodeLg2 = 0x1D;
        internal const int NvfxFpOpOpcodeStr = 0x20;
        internal const int NvfxFpOpOpcodeSfl = 0x21;
        internal const int NvfxFpOpOpcodeCos = 0x22;
        internal const int NvfxFpOpOpcodeSin = 0x23;
        internal const int NvfxFpOpOpcodePk2h = 0x24;
        internal const int NvfxFpOpOpcodeUp2h = 0x25;
        internal const int NvfxFpOpOpcodePk4ub = 0x27;
        internal const int NvfxFpOpOpcodeUp4ub = 0x28;
        internal const int NvfxFpOpOpcodePk2us = 0x29;
        internal const int NvfxFpOpOpcodeUp2us = 0x2A;
        internal const int NvfxFpOpOpcodeDp2a = 0x2E;
        internal const int NvfxFpOpOpcodeTxb = 0x31;
        internal const int NvfxFpOpOpcodeDp2 = 0x38;
        internal const int NvfxFpOpOpcodeNrm = 0x39;
        internal const int NvfxFpOpOpcodeDiv = 0x3A;
        internal const int NvfxFpOpOpcodeDivsq = 0x3B;
        internal const int NvfxFpOpOpcodeLif = 0x3C;
        internal const int NvfxFpOpOpcodeFenct = 0x3D;
        internal const int NvfxFpOpOpcodeFencb = 0x3E;
        internal const int NvfxFpOpOpcodeBrk = 0x40;
        internal const int NvfxFpOpOpcodeCal = 0x41;
        internal const int NvfxFpOpOpcodeIfe = 0x42;
        internal const int NvfxFpOpOpcodeLoop = 0x43;
        internal const int NvfxFpOpOpcodeRep = 0x44;
        internal const int NvfxFpOpOpcodeRet = 0x45;
    }
}
