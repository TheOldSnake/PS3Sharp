using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Collections.Immutable;
using System.IO.Hashing;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using static PS3Sharp.Cell.Rsx.ShaderGenerators.FragmentShader.FragmentShaderGenerator.FragmentInstruction;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators.FragmentShader
{
    internal sealed partial class FragmentShaderGenerator
    {
        // Program buffer
        [InlineArray(512)]
        private struct ShaderBuffer
        {
            private FragmentInstruction _instruction;
        }

        private readonly record struct LocalVariable(int Index, char Type);

        private static int _instructionSize = Unsafe.SizeOf<FragmentInstruction>();
        private readonly MemoryManager _memoryManager;

        private readonly ImmutableArray<string> _globals = ["r0", "r1", "r2", "r3", "r4", "cc0", "cc1"];
        private readonly List<LocalVariable> _locals = [];
        private readonly StringBuilderPool _stringBuilderPool = new();
        private ShaderBuffer _shaderBuffer;

        private uint _fragmentProgramAddress;                   // Address of fragment program
        private ulong _programHash;                             // Last hash
        private bool _isDirty;                                  // Requires reload and rehash

        internal ulong ProgramHash
        {
            get
            {
                if (_isDirty)
                {
                    UpdateFragmentProgram();
                }

                return _programHash;
            }
        }

        internal FragmentShaderGenerator(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal void InvalidateShader() => _isDirty = true;

        internal void SetFragmentProgramStart(uint address)
        {
            _fragmentProgramAddress = address;
            _isDirty = true;
        }

        private void UpdateFragmentProgram()
        {
            // Load program to shader buffer and update constants

            uint currentAddress = _fragmentProgramAddress;
            Span<FragmentInstruction> program = _shaderBuffer;
            int length = 0;

            // Note: we also load the constants to this buffer and hash them
            // Ideally we should avoid hashing constants

            for (int i = 0; i < program.Length; i++)
            {
                // Load instruction
                FragmentInstruction instruction = ReadFragmentInstruction(currentAddress);
                program[i] = instruction;
                currentAddress += (uint)_instructionSize;

                // Load constant and advance if needed
                if (instruction.HasImmediateSrc)
                {
                    FragmentInstruction constant = ReadFragmentInstruction(currentAddress);
                    program[i + 1] = constant;
                    i++;
                    currentAddress += (uint)_instructionSize;
                }

                // Last instruction
                if (instruction.ProgramEnd)
                {
                    length = i + 1;
                    break;
                }
            }

            _isDirty = false;

            // Return program hash
            _programHash = XxHash3.HashToUInt64(MemoryMarshal.Cast<FragmentInstruction, byte>(program[..length]));
        }

        internal string GenerateFragmentShader()
        {
            _locals.Clear();

            ReadOnlySpan<FragmentInstruction> program = _shaderBuffer;
            StringBuilder currentShader = _stringBuilderPool.GetBuilder(capacity: 5000);

            for (int i = 0; i < program.Length; i++)
            {
                FragmentInstruction instruction = program[i];
                HandleFragmentInstruction(currentShader, in instruction, i);

                if (instruction.HasImmediateSrc)
                {
                    i++;    // Skip constant
                }

                if (instruction.ProgramEnd)
                {
                    break;
                }
            }

            FinalizeFragmentShader(currentShader);

            string final = currentShader.ToString();    // Creates the string object
            _stringBuilderPool.ReturnBuilder(currentShader);

            return final;
        }

        private void HandleFragmentInstruction(StringBuilder codeResult, in FragmentInstruction instruction, int currentIndex)
        {
            ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);

            if (TryHandleSpecialOpcode(codeResult, in instruction))
            {
                return;
            }

            StringBuilder src0 = _stringBuilderPool.GetBuilder();
            StringBuilder src1 = _stringBuilderPool.GetBuilder();
            StringBuilder src2 = _stringBuilderPool.GetBuilder();

            StringBuilder destination = _stringBuilderPool.GetBuilder();
            StringBuilder destinationChannels = _stringBuilderPool.GetBuilder();
            StringBuilder srcResult = _stringBuilderPool.GetBuilder();

            AppendSourceName(src0, 0, in instruction, currentIndex);
            AppendSourceName(src1, 1, in instruction, currentIndex);
            AppendSourceName(src2, 2, in instruction, currentIndex);
            AppendDestinationName(destination, destinationChannels, in instruction);

            // TODO: Handle float16

            switch (instruction.Opcode)
            {
                case NvfxFpOpOpcodeMov:
                    srcResult.Append(src0);
                    break;

                case NvfxFpOpOpcodeMul:
                    srcResult.AppendFormat("({0} * {1})", src0, src1);
                    break;

                case NvfxFpOpOpcodeAdd:
                    srcResult.AppendFormat("({0} + {1})", src0, src1);
                    break;

                case NvfxFpOpOpcodeMad:
                    srcResult.AppendFormat("fma({0}, {1}, {2})", src0, src1, src2);
                    break;

                case NvfxFpOpOpcodeDp3:
                    srcResult.AppendFormat("vec4(dot(vec3({0}), vec3({1})))", src0, src1);
                    break;

                case NvfxFpOpOpcodeDp4:
                    srcResult.AppendFormat("vec4(dot(vec4({0}), vec4({1})))", src0, src1);
                    break;

                /* TODO: NVFX_FP_OP_OPCODE_DST */

                case NvfxFpOpOpcodeMin:
                    srcResult.AppendFormat("min({0}, {1})", src0, src1);
                    break;

                case NvfxFpOpOpcodeMax:
                    srcResult.AppendFormat("max({0}, {1})", src0, src1);
                    break;

                case NvfxFpOpOpcodeSlt:
                    srcResult.AppendFormat("vec4(lessThan({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeSge:
                    srcResult.AppendFormat("vec4(greaterThanEqual({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeSle:
                    srcResult.AppendFormat("vec4(lessThanEqual({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeSgt:
                    srcResult.AppendFormat("vec4(greaterThan({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeSne:
                    srcResult.AppendFormat("vec4(notEqual({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeSeq:
                    srcResult.AppendFormat("vec4(equal({0}, {1}))", src0, src1);
                    break;

                case NvfxFpOpOpcodeFrc:
                    srcResult.AppendFormat("fract({0})", src0);
                    break;

                case NvfxFpOpOpcodeFlr:
                    srcResult.AppendFormat("floor({0})", src0);
                    break;

                /* NVFX_FP_OP_OPCODE_PK4B */

                /* NVFX_FP_OP_OPCODE_UP4B */

                case NvfxFpOpOpcodeDdx:
                    srcResult.AppendFormat("dFdx({0})", src0);
                    break;

                case NvfxFpOpOpcodeDdy:
                    srcResult.AppendFormat("dFdy({0})", src0);
                    break;

                case NvfxFpOpOpcodeTex:
                    srcResult.AppendFormat("texture(u_tex{0}, getTexCoords({0}, {1}.xy))", instruction.TextureIndex, src0);
                    break;

                // These instuctiosn only take the x part ?
                // Need to check

                case NvfxFpOpOpcodeRcp:
                    srcResult.AppendFormat("(1.0f / {0}).xxxx", src0);
                    break;

                case NvfxFpOpOpcodeRsq:
                    srcResult.AppendFormat("(1.0f / abs(sqrt({0}.x))).xxxx", src0);
                    break;

                case NvfxFpOpOpcodeEx2:
                    srcResult.AppendFormat("vec4(exp2({0}.x))", src0);
                    break;

                case NvfxFpOpOpcodeLg2:
                    srcResult.AppendFormat("vec4(log2({0}.x))", src0);
                    break;

                case NvfxFpOpOpcodeCos:
                    srcResult.AppendFormat("cos({0}.xxxx)", src0);
                    break;

                case NvfxFpOpOpcodeSin:
                    srcResult.AppendFormat("sin({0}.xxxx)", src0);
                    break;

                case NvfxFpOpOpcodeDp2:
                    srcResult.AppendFormat("vec4(dot(vec2({0}), vec2({1})))", src0, src1);
                    break;

                case NvfxFpOpOpcodeTxb:
                    // Same as NVFX_FP_OP_OPCODE_TEX, but with a bias ?
                    srcResult.AppendFormat("/* TODO */ texture(u_tex{0}, getTexCoords({0}, {1}.xy), {2}.x)", instruction.TextureIndex, src0, src1);
                    break;

                case NvfxFpOpOpcodeNrm:
                    // Normalize the xyz part, and extend z from the output to make vec4
                    srcResult.AppendFormat("normalize3(vec3({0})).xyzz", src0);
                    break;

                case NvfxFpOpOpcodeDiv:
                    srcResult.AppendFormat("({0} / {1}.x)", src0, src1);
                    break;

                case NvfxFpOpOpcodeDivsq:
                    srcResult.AppendFormat("({0} / abs(sqrt({1})))", src0, src1);
                    break;

                default: 
                    throw new NotImplementedException($"unimplemented Fragment op = 0x{instruction.Opcode:X}");
            }

            if (instruction.Saturate)
            {
                ShaderGeneratorHelpers.Clamp(srcResult);
            }

            float scale = GetScale(instruction);

            if (scale != 1.000f)
            {
                ShaderGeneratorHelpers.Scale(srcResult, scale);
            }

            if (!instruction.IsConditional)
            {
                codeResult.AppendFormat("{0}.{1} = {2}.{1};", destination, destinationChannels, srcResult);
                codeResult.AppendLine();
            }
            else
            {
                AssignConditionally(codeResult, destination, destinationChannels, srcResult, instruction);
            }

            _stringBuilderPool.ReturnBuilder(srcResult);
            _stringBuilderPool.ReturnBuilder(destinationChannels);
            _stringBuilderPool.ReturnBuilder(destination);

            _stringBuilderPool.ReturnBuilder(src2);
            _stringBuilderPool.ReturnBuilder(src1);
            _stringBuilderPool.ReturnBuilder(src0);
        }

        private bool TryHandleSpecialOpcode(StringBuilder codeResult, in FragmentInstruction instruction)
        {
            bool isHandled = false;

            if (instruction.Opcode == NvfxFpOpOpcodeNop)
            {
                codeResult.Append("// Nop");
                isHandled = true;
            }

            if (instruction.Opcode == NvfxFpOpOpcodeFenct)
            {
                codeResult.Append("// Fenct");
                isHandled = true;
            }

            if (instruction.Opcode == NvfxFpOpOpcodeFencb)
            {
                codeResult.Append("// Fencb");
                isHandled = true;
            }

            if (instruction.Opcode == NvfxFpOpOpcodeKil)
            {
                if (instruction.IsConditional)
                {
                    DiscardConditionally(codeResult, in instruction);
                }
                else
                {
                    codeResult.Append("discard;");
                }

                isHandled = true;
            }

            if (isHandled)
            {
                codeResult.AppendLine();
            }

            return isHandled;
        }

        private void AppendSourceName(StringBuilder destination, int sourceNumber, in FragmentInstruction instruction, int currentIndex)
        {
            Src src = instruction.GetSrc(sourceNumber);
            bool isAbsolute = instruction.IsSrcAbsolute(sourceNumber);
            bool isNegated = src.Negate;

            switch (src.Type)
            {
                case 0: // Local
                    AppendLocalSrcName(destination, in src);
                    break;

                case 1: // Global
                    AppendGlobalSrcName(destination, in instruction);
                    break;

                case 2: // Immediate
                    AppendImmediateSrcName(destination, currentIndex);
                    break;

                default:
                    throw new InvalidOperationException($"Unknown src type = {src.Type}");
            }

            // Source swizzle
            ShaderGeneratorHelpers.AppendIndexedSwizzle(destination, src.SwizzleX, src.SwizzleY, src.SwizzleZ, src.SwizzleW, appendDot: true);

            // Abs & Neg
            if (isAbsolute)
            {
                ShaderGeneratorHelpers.Abs(destination);
            }

            if (isNegated)
            {
                ShaderGeneratorHelpers.Negate(destination);
            }
        }

        private void AppendLocalSrcName(StringBuilder destination, in Src src)
        {
            int index = src.TempIndex;
            char type = src.IsFp16 ? 'h' : 'r';
            destination.AppendFormat("{0}{1}", type, index);

            // r0 - r4 are global
            bool isGlobal = type == 'r' && index <= 4;

            if (!isGlobal)
            {
                AddLocalVariable(index, type);
            }
        }

        private void AppendGlobalSrcName(StringBuilder destination, in FragmentInstruction instruction)
        {
            string name = InputNames[instruction.SourceIndex];

            // A bit hardcoding
            if (name == "fs_wpos")   // fs_wpos -> gl_FragCoord
            {
                destination.Append("gl_FragCoord");
                return;
            }

            if (name.StartsWith("fs_tex") && instruction.PerspectiveCorrection)
            {
                destination.AppendFormat("({0} * gl_FragCoord.w)", name);
                return;
            }

            // From RPCS3: Reading from registers 1 and 2 (COL0 and COL1) is clamped to (0, 1)
            if (name == "fs_col0" || name == "fs_col1")
            {
                destination.AppendFormat("clamp({0}, 0.0, 1.0)", name);
                return;
            }

            destination.Append(name);
        }

        private void AppendImmediateSrcName(StringBuilder destination, int currentIndex)
        {
            // An immediate is right after the instruction       
            int immediateIndex = currentIndex + 1;
            Vector4 value = _shaderBuffer[immediateIndex].AsVector4();
            destination.AppendFormat("vec4({0}f, {1}f, {2}f, {3}f)", value.X, value.Y, value.Z, value.W);
        }

        private void AppendDestinationName(StringBuilder name, StringBuilder channels, in FragmentInstruction instruction)
        {
            if (instruction.NoDest)
            {
                AppendNoDestName(name, in instruction);
            }
            else
            {
                AppendRegDestName(name, in instruction);
            }

            // Dest swizzle
            ShaderGeneratorHelpers.AppendMaskedSwizzle(channels, instruction.XMask, instruction.YMask, instruction.ZMask, instruction.WMask, appendDot: false);
        }

        private void AppendNoDestName(StringBuilder name, in FragmentInstruction instruction)
        {
            if (instruction.SetCC)
            {
                name.AppendFormat("cc{0}", instruction.CCIndex);
            }
            else
            {
                name.Append("dummy");
            }
        }

        private void AppendRegDestName(StringBuilder name, in FragmentInstruction instruction)
        {
            int index = instruction.DestinationIndex;
            char type = instruction.IsDestinationFp16 ? 'h' : 'r';
            name.AppendFormat("{0}{1}", type, index);

            // r0 - r4 are global
            bool isGlobal = type == 'r' && index <= 4;

            if (!isGlobal)
            {
                AddLocalVariable(index, type);
            }
        }

        private void AssignConditionally(StringBuilder codeResult, StringBuilder destination, StringBuilder destinationChannels, StringBuilder srcResult, FragmentInstruction instruction)
        {
            // Generate and swizzle the condition register
            StringBuilder cc = _stringBuilderPool.GetBuilder();
            cc.AppendFormat("cc{0}", instruction.CCIndex);
            ShaderGeneratorHelpers.AppendIndexedSwizzle(cc, instruction.CCSwizzleX, instruction.CCSwizzleY, instruction.CCSwizzleZ, instruction.CCSwizzleW, appendDot: true);

            string condition = GetCondition(in instruction);
            int numberOfChannels = destinationChannels.Length;

            // Assign based on channel-wise comparison - we can also use mix()
            for (int i = 0; i < numberOfChannels; i++)
            {
                if (i > 0)
                {
                    ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);
                }

                char currentChannel = ShaderGeneratorHelpers.GetChannel(i);
                codeResult.AppendFormat("if({0}.{1} {2} 0.0f) {3}.{4} = {5}.{4};", cc, currentChannel, condition, destination, destinationChannels, srcResult);
                codeResult.AppendLine();
            }

            // Return borrowed builder
            _stringBuilderPool.ReturnBuilder(cc);
        }

        private void DiscardConditionally(StringBuilder codeResult, in FragmentInstruction instruction)
        {
            // Generate and swizzle the condition register
            StringBuilder cc = _stringBuilderPool.GetBuilder();
            cc.AppendFormat("cc{0}", instruction.CCIndex);
            ShaderGeneratorHelpers.AppendIndexedSwizzle(cc, instruction.CCSwizzleX, instruction.CCSwizzleY, instruction.CCSwizzleZ, instruction.CCSwizzleW, appendDot: true);
            int ccChannelCount = 4;

            string condition = GetCondition(in instruction);

            // Discard if any check is true
            for (int i = 0; i < ccChannelCount; i++)
            {
                if (i > 0)
                {
                    ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);
                }

                char currentChannel = ShaderGeneratorHelpers.GetChannel(i);
                codeResult.AppendFormat("if({0}.{1} {2} 0.0f) discard;", cc, currentChannel, condition);
                codeResult.AppendLine();
            }

            // Return borrowed builder
            _stringBuilderPool.ReturnBuilder(cc);
        }

        private string GetCondition(in FragmentInstruction instruction)
        {
            if (instruction.ExecuteIfLess && instruction.ExecuteIfEqual)
            {
                return "<=";
            }
            else if (instruction.ExecuteIfGreater && instruction.ExecuteIfEqual)
            {
                return ">=";
            }
            else if (instruction.ExecuteIfGreater && instruction.ExecuteIfLess)
            {
                return "!=";
            }
            else if (instruction.ExecuteIfGreater)
            {
                return ">";
            }
            else if (instruction.ExecuteIfLess)
            {
                return "<";
            }
            else if (instruction.ExecuteIfEqual)
            {
                return "==";
            }

            throw new InvalidOperationException("No comparator flag is set");
        }

        private void AddLocalVariable(int index, char type)
        {
            LocalVariable local = new(index, type);

            if (!_locals.Contains(local))
            {
                _locals.Add(local);
            }
        }

        private float GetScale(FragmentInstruction instruction)
        {
            return instruction.Scale switch
            {
                0 => 1.000f,
                1 => 2.000f,
                2 => 4.000f,
                3 => 8.000f,

                5 => 0.500f,
                6 => 0.250f,
                7 => 0.125f,
                _ => 1.000f,
            };
        }

        private string GetCast(int numberOfChannels)
        {
            return numberOfChannels switch
            {
                1 => "float",
                2 => "vec2",
                3 => "vec3",
                4 => "vec4",
                _ => throw new Exception($"Invalid number of channels: {numberOfChannels}"),
            };
        }

        private uint Read32(uint address)
        {
            // For some reason 16-bits are swapped
            uint value = _memoryManager.Read<BigEndian<uint>>(address);
            return (value >> 16) | (value << 16);
        }

        private FragmentInstruction ReadFragmentInstruction(uint address)
        {
            int raw0 = (int)Read32(address + 0);
            int raw1 = (int)Read32(address + 4);
            int raw2 = (int)Read32(address + 8);
            int raw3 = (int)Read32(address + 12);

            FragmentInstruction instruction = new()
            {
                OpDestRaw = raw0,
                Src0Raw = raw1,
                Src1Raw = raw2,
                Src2Raw = raw3
            };

            return instruction;
        }

        private void FinalizeFragmentShader(StringBuilder shaderBody)
        {
            // Borrow a temporary builder for the header
            StringBuilder header = _stringBuilderPool.GetBuilder();

            // Add the base
            header.AppendFormat("{0}", _fragmentProgramBase);
            header.AppendLine();

            // Add the main_cg()
            header.Append("void main_cg() {");
            header.AppendLine();

            // Declare all local variables inside main_cg
            DeclareLocals(header);

            // Insert the header at the start
            shaderBody.Insert(0, header);

            // Add the end of main_cg()
            shaderBody.Append('}');
            shaderBody.AppendLine();
            shaderBody.AppendLine();

            // Add the main()
            shaderBody.Append(_fragmentProgramEnd);

            // Return the borrowed builder
            _stringBuilderPool.ReturnBuilder(header);
        }

        private void DeclareLocals(StringBuilder destination)
        {
            // Declare all local variables inside main_cg
            foreach (LocalVariable local in _locals)
            {
                ShaderGeneratorHelpers.AppendMainCgIndentation(destination);
                destination.AppendFormat("vec4 {0}{1} = vec4(0.0f);", local.Type, local.Index);
                destination.AppendLine();
            }

            destination.AppendLine();
        }
    }
}
