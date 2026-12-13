using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {   
        internal readonly struct RsxCommand
        {
            // Constant masks/shifts based on PSL1GHT
            internal const int RsxMethodFlagNoIncrement = 0x40000000;
            internal const int RsxMethodFlagJump = 0x20000000;
            internal const int RsxMethodFlagCall = 0x00000002;
            internal const int RsxMethodFlagReturn = 0x00020000;
            internal const int RsxMaxMethodCount = 0x000007FF;
            internal const int RsxMethodCountShift = 18;
            internal const int RsxSubchannelShift = 13;

            // Command storage
            internal int Raw { get; init; }

            // Helpers
            internal readonly bool NonIncrement => (Raw & RsxMethodFlagNoIncrement) != 0;
            internal readonly bool Jump => (Raw & RsxMethodFlagJump) != 0;
            internal readonly bool Call => (Raw & RsxMethodFlagCall) != 0;
            internal readonly bool Return => (Raw & RsxMethodFlagReturn) != 0;
            internal readonly bool IsFlowControl => Jump || Call || Return;

            internal readonly int MethodCount => (Raw >> RsxMethodCountShift) & RsxMaxMethodCount;
            internal readonly NvCommand MethodRegister => (NvCommand)(Raw & 0xFFFF);
            internal readonly int MethodSubChannel => (Raw >> RsxSubchannelShift) & 0x7;
            internal readonly uint JumpOffset => (uint)(Raw & 0x1FFFFFFC);
            internal readonly uint CallOffset => (uint)(Raw & 0x1FFFFFFC);
        }
    }
}
