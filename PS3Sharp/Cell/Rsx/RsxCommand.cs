using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {   
        internal readonly struct RsxCommand
        {
            internal int Raw { get; init; }

            internal readonly bool NonIncrement => (Raw & RsxMethodFlagNoIncrement) != 0;
            internal readonly bool Jump => (Raw & RsxMethodFlagJump) != 0;
            internal readonly bool Call => (Raw & RsxMethodFlagCall) != 0;
            internal readonly bool Return => (Raw & RsxMethodFlagReturn) != 0;

            internal readonly int MethodCount => (Raw >> RsxMethodCountShift) & RsxMaxMethodCount;
            internal readonly int MethodRegister => Raw & 0xFFFF;
            internal readonly int MethodSubChannel => (Raw >> RsxSubchannelShift) & 0x7;
            internal readonly int JumpOffset => Raw & 0x1FFFFFFF;               // >> (31 - 31)
            internal readonly int CallOffset => (Raw >> 2) & 0x3FFFFFFF;        // >> (31 - 29)    
        }
    }
}
