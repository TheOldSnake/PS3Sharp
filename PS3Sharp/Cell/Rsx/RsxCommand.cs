using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {   
        internal readonly struct RsxCommand
        {
            // Constant masks/shifts based on PSL1GHT/RPCS3

            internal const uint RsxMethodOldJumpCmdMask = 0xE0000003;
            internal const uint RsxMethodOldJumpCmd = 0x20000000;
            internal const uint RsxMethodOldJumpOffsetMask = 0x1FFFFFFC;

            internal const uint RsxMethodNewJumpCmdMask = 0xE0000003;
            internal const uint RsxMethodNewJumpCmd = 0x00000001;
            internal const uint RsxMethodNewJumpOffsetMask = 0xFFFFFFFC;

            internal const uint RsxMethodCallCmdMask = 0x00000003;
            internal const uint RsxMethodCallCmd = 0x00000002;
            internal const uint RsxMethodCallOffsetMask = 0x1FFFFFFC;

            internal const uint RsxMethodReturnCmd = 0x00020000;
            internal const uint RsxMethodReturnMask = 0xFFFF0003;

            internal const int RsxMethodFlagNoIncrement = 0x40000000;
            internal const int RsxMaxMethodCount = 0x000007FF;
            internal const int RsxMethodCountShift = 18;
            internal const int RsxSubchannelShift = 13;

            // Command storage
            internal int Raw { get; init; }

            // Helpers
            internal readonly bool IsCall => ((uint)Raw & RsxMethodCallCmdMask) == RsxMethodCallCmd;
            internal readonly bool IsReturn => ((uint)Raw & RsxMethodReturnMask) == RsxMethodReturnCmd;
            internal readonly bool IsJump => IsOldJump || IsNewJump;

            internal readonly bool IsFlowControl => IsJump || IsCall || IsReturn;
            internal readonly bool NonIncrement => (Raw & RsxMethodFlagNoIncrement) != 0;
            internal readonly int MethodCount => (Raw >> RsxMethodCountShift) & RsxMaxMethodCount;

            internal readonly NvCommand MethodRegister => (NvCommand)(Raw & 0xFFFF);
            internal readonly int MethodSubChannel => (Raw >> RsxSubchannelShift) & 0x7;
            internal readonly uint JumpOffset => IsOldJump ? OldJumpOffset : NewJumpOffset;
            internal readonly uint CallOffset => (uint)Raw & RsxMethodCallOffsetMask;

            private readonly uint OldJumpOffset => (uint)Raw & RsxMethodOldJumpOffsetMask;
            private readonly uint NewJumpOffset => (uint)Raw & RsxMethodNewJumpOffsetMask;
            private readonly bool IsOldJump => ((uint)Raw & RsxMethodOldJumpCmdMask) == RsxMethodOldJumpCmd;
            private readonly bool IsNewJump => ((uint)Raw & RsxMethodNewJumpCmdMask) == RsxMethodNewJumpCmd;
        }
    }
}
