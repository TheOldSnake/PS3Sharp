using PS3Sharp.Common;
using System.Diagnostics;
using System.IO.Hashing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using static PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader.VertexShaderGenerator.VertexInstruction;

namespace PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader
{
    internal sealed partial class VertexShaderGenerator
    {
        // Program buffer
        [InlineArray(512)]
        private struct ShaderBuffer 
        {
            private VertexInstruction _instruction;
        }

        private readonly StringBuilderPool _stringBuilderPool = new();
        private ShaderBuffer _shaderBuffer;
        private int _loadIndex;                   // Index to start loading instructions
        private int _currentLoadIndex;            // Current load position
        private int _programStartIndex;           // Index to start generating shader from
        private ulong _programHash;               // Last hash
        private bool _isDirty;                    // Requires re-hash

        internal ulong ProgramHash
        {
            get
            {
                if (_isDirty)
                {
                    UpdateHash();
                }

                return _programHash;
            }
        }

        internal void SetShaderLoadIndex(uint index)
        {
            _loadIndex = (int)index;
            _currentLoadIndex = _loadIndex;
            _isDirty = true;
        }

        internal void SetShaderProgramStart(uint index)
        {
            _programStartIndex = (int)index;
            _isDirty = true;
        }

        internal void UploadInstruction(uint raw0, uint raw1, uint raw2, uint raw3)
        {
            VertexInstruction instruction = new()
            {
                Raw0 = (int)raw0,
                Raw1 = (int)raw1,
                Raw2 = (int)raw2,
                Raw3 = (int)raw3,
            };

            _shaderBuffer[_currentLoadIndex++] = instruction;
            _isDirty = true;
        }

        internal string GenerateVertexShader()
        {
            ReadOnlySpan<VertexInstruction> program = _shaderBuffer[_programStartIndex..];
            StringBuilder currentShader = _stringBuilderPool.GetBuilder(capacity: 5000);

            for (int i = 0; i < program.Length; i++)
            {
                VertexInstruction instruction = program[i];
                HandleVectorInstruction(currentShader, in instruction);
                HandleScalarInstruction(currentShader, in instruction);

                if (instruction.End)
                {
                    break;
                }
            }

            FinalizeVertexShader(currentShader);
            string final = currentShader.ToString();  // Creates the string object

            _stringBuilderPool.ReturnBuilder(currentShader);
            return final;
        }

        private void HandleVectorInstruction(StringBuilder codeResult, in VertexInstruction instruction)
        {
            ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);

            if (instruction.VectorOp == NvfxVpInstVecOpNop)
            {
                codeResult.Append("// Vec Nop");
                codeResult.AppendLine();
                return;
            }

            StringBuilder src0 = _stringBuilderPool.GetBuilder();
            StringBuilder src1 = _stringBuilderPool.GetBuilder();
            StringBuilder src2 = _stringBuilderPool.GetBuilder();

            StringBuilder destination = _stringBuilderPool.GetBuilder();
            StringBuilder destinationChannels = _stringBuilderPool.GetBuilder();
            StringBuilder srcResult = _stringBuilderPool.GetBuilder();

            AppendSourceName(src0, 0, in instruction);
            AppendSourceName(src1, 1, in instruction);
            AppendSourceName(src2, 2, in instruction);
            AppendDestinationName(destination, destinationChannels, in instruction, isScalar: false);

            switch (instruction.VectorOp)
            {
                case NvfxVpInstVecOpMov:
                    srcResult.Append(src0);
                    break;

                case NvfxVpInstVecOpMul:
                    srcResult.AppendFormat("({0} * {1})", src0, src1);
                    break;

                case NvfxVpInstVecOpAdd:
                    // For some reason ADD works with src0 and src2, so this is not a bug.
                    srcResult.AppendFormat("({0} + {1})", src0, src2);
                    break;

                case NvfxVpInstVecOpMad:
                    srcResult.AppendFormat("fma({0}, {1}, {2})", src0, src1, src2);
                    break;

                case NvfxVpInstVecOpDp3:
                    srcResult.AppendFormat("vec4(dot(vec3({0}), vec3({1})))", src0, src1);
                    break;

                case NvfxVpInstVecOpDph:
                    srcResult.AppendFormat("vec4(dot(vec4({0}.xyz, 1.0), vec4({1})))", src0, src1);
                    break;

                case NvfxVpInstVecOpDp4:
                    srcResult.AppendFormat("vec4(dot(vec4({0}), vec4({1})))", src0, src1);
                    break;

                /* TODO: NVFX_VP_INST_VEC_OP_DST */

                case NvfxVpInstVecOpMin:
                    srcResult.AppendFormat("min({0}, {1})", src0, src1);
                    break;

                case NvfxVpInstVecOpMax:
                    srcResult.AppendFormat("max({0}, {1})", src0, src1);
                    break;

                case NvfxVpInstVecOpSlt:
                    srcResult.AppendFormat("vec4(lessThan({0}, {1}))", src0, src1);
                    break;

                case NvfxVpInstVecOpSge:
                    srcResult.AppendFormat("vec4(greaterThanEqual({0}, {1}))", src0, src1);
                    break;

                case NvfxVpInstVecOpArl:
                    srcResult.AppendFormat("ivec4({0})", src0);
                    break;

                case NvfxVpInstVecOpFrc:
                    srcResult.AppendFormat("fract({0})", src0);
                    break;

                case NvfxVpInstVecOpFlr:
                    srcResult.AppendFormat("floor({0})", src0);
                    break;

                case NvfxVpInstVecOpSeq:
                    srcResult.AppendFormat("vec4(equal({0}, {1}))", src0, src1);
                    break;

                /* todo: NVFX_VP_INST_VEC_OP_SFL */

                case NvfxVpInstVecOpSgt:
                    srcResult.AppendFormat("vec4(greaterThan({0}, {1}))", src0, src1);
                    break;

                case NvfxVpInstVecOpSle:
                    srcResult.AppendFormat("vec4(lessThanEqual({0}, {1}))", src0, src1);
                    break;

                case NvfxVpInstVecOpSne:
                    srcResult.AppendFormat("vec4(notEqual({0}, {1}))", src0, src1);
                    break;

                default:
                    throw new NotImplementedException($"unimplemented vector op = {instruction.VectorOp:X}");
            }

            if (instruction.Saturate)
            {
                ShaderGeneratorHelpers.Clamp(srcResult);
            }

            if (!instruction.CondEnabled)
            {
                codeResult.AppendFormat("{0}.{1} = {2}.{1};", destination, destinationChannels, srcResult);
                codeResult.AppendLine();
            }
            else
            {
                AssignConditionally(instruction, codeResult, destination, destinationChannels, srcResult);
            }

            _stringBuilderPool.ReturnBuilder(srcResult);
            _stringBuilderPool.ReturnBuilder(destinationChannels);
            _stringBuilderPool.ReturnBuilder(destination);

            _stringBuilderPool.ReturnBuilder(src2);
            _stringBuilderPool.ReturnBuilder(src1);
            _stringBuilderPool.ReturnBuilder(src0);
        }

        private void HandleScalarInstruction(StringBuilder codeResult, in VertexInstruction instruction)
        {
            // Not sure how scalar work
            // Big TODO here

            if (instruction.ScalarOp == NvfxVpInstScaOpNop)
            {
                // codeResult.Append("// Sca Nop");
                // codeResult.AppendLine();
                return;
            }

            ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);

            StringBuilder src2 = _stringBuilderPool.GetBuilder();

            StringBuilder destination = _stringBuilderPool.GetBuilder();
            StringBuilder destinationChannels = _stringBuilderPool.GetBuilder();
            StringBuilder srcResult = _stringBuilderPool.GetBuilder();

            AppendSourceName(src2, 2, in instruction);
            AppendDestinationName(destination, destinationChannels, in instruction, isScalar: true);

            switch (instruction.ScalarOp)
            {
                case NvfxVpInstScaOpRcp:
                    srcResult.AppendFormat("vec4(1.0f / {0})", src2);
                    break;

                case NvfxVpInstScaOpRsq: // Was using inversesqrt
                    srcResult.AppendFormat("(1.0f / sqrt(max({0}, 0.0000000001))).xxxx", src2);
                    break;

                case NvfxVpInstScaOpExp:
                    srcResult.AppendFormat("exp({0})", src2);
                    break;

                case NvfxVpInstScaOpLog:
                    srcResult.AppendFormat("log({0})", src2);
                    break;

                case NvfxVpInstScaOpLg2:
                    srcResult.AppendFormat("log2({0})", src2);
                    break;

                case NvfxVpInstScaOpEx2:
                    srcResult.AppendFormat("exp2({0})", src2);
                    break;

                default:
                    throw new NotImplementedException($"unimplemented scalar op = {instruction.ScalarOp:X}");
            }

            codeResult.AppendFormat("{0}.{1} = {2}.{1};", destination, destinationChannels, srcResult);
            codeResult.AppendLine();

            _stringBuilderPool.ReturnBuilder(srcResult);
            _stringBuilderPool.ReturnBuilder(destinationChannels);
            _stringBuilderPool.ReturnBuilder(destination);

            _stringBuilderPool.ReturnBuilder(src2);
        }

        private void AppendSourceName(StringBuilder destination, int sourceNumber, in VertexInstruction instruction)
        {
            Src src = instruction.GetSrc(sourceNumber);
            bool isAbsolute = instruction.IsSrcAbsolute(sourceNumber);
            bool isNegated = src.Negate;

            switch (src.Type)
            {
                // Temporary register
                case 1:
                    AppendTempSrcName(destination, in src);
                    break;

                // Global
                case 2:
                    AppendGlobalSrcName(destination, in instruction);
                    break;

                // Constant
                case 3:
                    AppendConstSrcName(destination, in instruction);
                    break;

                default:
                    throw new Exception($"Unknown src type = {src.Type}");
            }

            // Source swizzle
            ShaderGeneratorHelpers.AppendIndexedSwizzle(destination, src.SrcSwizzleX, src.SrcSwizzleY, src.SrcSwizzleZ, src.SrcSwizzleW, appendDot: true);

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

        private static void AppendTempSrcName(StringBuilder destination, in Src src)
        {
            destination.AppendFormat("r[{0}]", src.TempID);
        }

        private static void AppendGlobalSrcName(StringBuilder destination, in VertexInstruction instruction)
        {
            destination.Append(InputNames[instruction.InputSrc]);
        }

        private static void AppendConstSrcName(StringBuilder destination, in VertexInstruction instruction)
        {
            // Constant index
            int constSrcIndex = instruction.ConstSrc;

            if (instruction.IsIndexedConst)
            {
                // Index is offseted by addr0 / addr1
                // The swizzle selects a single channel from the address register
                char addressRegChannel = ShaderGeneratorHelpers.GetChannel(instruction.AddrRegSwizzle);
                destination.AppendFormat("c[{0} + addr{1}.{2}]", constSrcIndex, instruction.AddrRegSel, addressRegChannel);
            }
            else
            {
                // Direct index
                destination.AppendFormat("c[{0}]", constSrcIndex);
            }
        }

        private void AppendDestinationName(StringBuilder name, StringBuilder channels, in VertexInstruction instruction, bool isScalar = false)
        {
            if (instruction.IsDestGlobalOutput(isScalar) && instruction.Dest != 0x1F)
            {
                // Writes to global output
                AppendGlobalOutputName(name, in instruction);
            }

            if (instruction.GetTempRegIndex(isScalar) != 0x3F)
            {
                // Writes to temp/addr reg
                AppendRegOutputName(name, in instruction, isScalar);
            }

            if (name.Length == 0)
            {
                // Writes to CC when neither of the above is true
                AppendCcOutputName(name, in instruction);
            }

            // Dest swizzle
            (bool xMask, bool yMask, bool zMask, bool wMask) = instruction.GetMasks(isScalar);
            ShaderGeneratorHelpers.AppendMaskedSwizzle(channels, xMask, yMask, zMask, wMask, appendDot: false);
        }

        private static void AppendGlobalOutputName(StringBuilder name, in VertexInstruction instruction)
        {
            int outputIndex = instruction.Dest;                     // Global output register index
            name.Append(OutputNames[outputIndex]);
        }

        private static void AppendCcOutputName(StringBuilder name, in VertexInstruction instruction)
        {
            // TODO: Double assignment on a output and a cc register
            Trace.Assert(name.Length == 0, $"[VertexShaderGenerator] TODO: Double assignment on output and cc");

            int ccIndex = instruction.CondRegSel;                   // Condition register index
            name.AppendFormat("cc{0}", ccIndex);
        }

        private static void AppendRegOutputName(StringBuilder name, in VertexInstruction instruction, bool isScalar)
        {
            // TODO: Double assignment on a output and a temporary register
            Trace.Assert(name.Length == 0, $"[VertexShaderGenerator] TODO: Double assignment on output and temp");

            bool isDestAddr = instruction.IsDestAddressReg();       // Is writing to address register?
            int tempIndex = instruction.GetTempRegIndex(isScalar);  // Temporary register index
            int addrIndex = instruction.VecDestTemp;                // Address register index

            if (isDestAddr)
            {
                // Writes to addr reg
                name.AppendFormat("addr{0}", addrIndex);
            }
            else
            {
                // Writes to temporary reg
                name.AppendFormat("r[{0}]", tempIndex);
            }
        }

        private void AssignConditionally(VertexInstruction instruction, StringBuilder codeResult, StringBuilder destination, StringBuilder destinationChannels, StringBuilder srcResult)
        {
            // Select CC and append swizzle
            StringBuilder cc = _stringBuilderPool.GetBuilder();
            cc.AppendFormat("cc{0}", instruction.CondRegSel);
            ShaderGeneratorHelpers.AppendIndexedSwizzle(cc, instruction.CondSwizzleX, instruction.CondSwizzleY, instruction.CondSwizzleZ, instruction.CondSwizzleW, appendDot: true);

            string condition = GetCondition(instruction.Cond);

            // We can also use mix() instead of if statments
            for (int i = 0; i < destinationChannels.Length; i++)
            {
                if (i > 0)
                {
                    ShaderGeneratorHelpers.AppendMainCgIndentation(codeResult);
                }

                // if cc.currentChannel [operator] 0.0f => assign dest.currentChannel = src.currentChannel
                char currentChannel = ShaderGeneratorHelpers.GetChannel(i);
                codeResult.AppendFormat("if({0}.{1} {2} 0.0f) {3}.{4}.{1} = {5}.{4}.{1};", cc, currentChannel, condition, destination, destinationChannels, srcResult);
                codeResult.AppendLine();
            }

            _stringBuilderPool.ReturnBuilder(cc);
        }

        private string GetCondition(int condition)
        {
            return condition switch
            {
                1 => "<",   // Less than
                2 => "==",  // Equal
                3 => "<=",  // Less than equal
                4 => ">",   // Greater than
                5 => "!=",  // Not equal
                6 => ">=",  // Greater than equal

                _ => throw new NotImplementedException($"[VertexShaderGenerator] Unknown condition: {condition}")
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

        private void FinalizeVertexShader(StringBuilder shaderBody)
        {
            // Borrow a temporary builder for the header
            StringBuilder header = _stringBuilderPool.GetBuilder();

            // Add the base
            header.Append(_vertexProgramBase);
            header.AppendLine();
            header.AppendLine();

            // Add main_cg()
            header.Append("void main_cg(){");
            header.AppendLine();

            // Insert the header
            shaderBody.Insert(0, header);

            // End of main_cg()
            shaderBody.Append('}');
            shaderBody.AppendLine();
            shaderBody.AppendLine();

            // Add main()
            shaderBody.Append(_vertexProgramEnd);

            _stringBuilderPool.ReturnBuilder(header);
        }

        private void UpdateHash()
        {
            ReadOnlySpan<VertexInstruction> program = _shaderBuffer[_programStartIndex..];
            int length = 0;

            // Determine program length
            for (int i = 0; i < program.Length; i++)
            {
                if (program[i].End)
                {
                    length = i + 1;
                }
            }

            // Update hash
            _programHash = XxHash3.HashToUInt64(MemoryMarshal.Cast<VertexInstruction, byte>(program[..length]));
            _isDirty = false;
        }
    }
}