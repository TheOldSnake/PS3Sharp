using PS3Sharp.Cell;
using PS3Sharp.Common;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Ppu.PpuThread;

namespace PS3Sharp.OS.Modules
{
    internal static class CellSync2
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellSync2MutexAttribute : IPS3Struct
        {
            internal BigEndian<uint> SdkVersion;
            internal BigEndian<ushort> ThreadTypes;
            internal BigEndian<ushort> MaxWaiters;
            internal byte Recursive;
            internal byte Padding;
            internal Name Name;
            internal MutexReserved Reserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct CellSync2SemaphoreAttribute : IPS3Struct
        {
            internal BigEndian<uint> SdkVersion;
            internal BigEndian<ushort> ThreadTypes;
            internal BigEndian<ushort> MaxWaiters;
            internal Name Name;
            internal AttributeReserved Reserved;
        }

        [InlineArray(32)]
        internal struct Name
        {
            private byte _element;
        }

        [InlineArray(86)]
        internal struct MutexReserved
        {
            private byte _element;
        }

        [InlineArray(88)]
        internal struct AttributeReserved
        {
            private byte _element;
        }
    }
}
