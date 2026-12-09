using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PS3Sharp.Cell.Ppu
{
    internal sealed unsafe partial class PpuThread
    {
        // Unmanaged State
        [StructLayout(LayoutKind.Sequential)]
        internal struct PpuState
        {
            internal uint PC;                     // Program Counter
            internal uint LR;                     // Link Register      
            internal uint TB;                     // Time Base Register -- is this global, or per thread ?
            internal uint VrSave;                 // Vector Save/Restore Register, default value = 0xFFFFFFFF
            internal ConditionRegister CR;        // Condition Register
            internal ulong Ctr;                   // Count Register
            internal XerRegister Xer;             // XER Register
            internal PpuGprArray Gpr;
            internal PpuFprArray Fpr;
            internal PpuVrArray Vrf;
            internal void* Context;
        }

        [InlineArray(32)]
        internal struct PpuGprArray
        {
            private PpuGpr _element;
        }

        [InlineArray(32)]
        internal struct PpuFprArray
        {
            private PpuFpr _element;
        }

        [InlineArray(32)]
        internal struct PpuVrArray
        {
            private PpuVr _element;
        }
    }
}
