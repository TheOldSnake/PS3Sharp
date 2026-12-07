using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {   
        internal readonly struct RsxCommand
        {
            internal uint Raw { get; init; }

            internal readonly bool NonIncrement => (Raw & RsxMethodFlagNoIncrement) != 0;
            internal readonly bool Jump => (Raw & RsxMethodFlagJump) != 0;
            internal readonly bool Call => (Raw & RsxMethodFlagCall) != 0;
            internal readonly bool Return => (Raw & RsxMethodFlagReturn) != 0;

            internal readonly uint MethodCount => (Raw >> RsxMethodCountShift) & RsxMaxMethodCount;
            internal readonly uint MethodRegister => Raw & 0xFFFF;
            internal readonly uint MethodSubChannel => (Raw >> RsxSubchannelShift) & 0x7;
            internal readonly uint JumpOffset => Raw & 0x1FFFFFFF; // >> (31 - 31)
            internal readonly uint CallOffset => Raw >> 2;         // >> (31 - 29)    
        }
    }
}
