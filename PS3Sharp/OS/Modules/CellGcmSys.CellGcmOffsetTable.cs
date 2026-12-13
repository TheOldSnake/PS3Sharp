using PS3Sharp.Cell;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Runtime.InteropServices;

namespace PS3Sharp.OS.Modules
{
    internal sealed partial class CellGcmSys
    {
        // Offset tables addresses
        [StructLayout(LayoutKind.Sequential)]
        internal readonly struct CellGcmOffsetTable : IPS3Struct
        {
            // Constants
            internal const int PageShift = 20;
            internal const uint PageMask = 0xFFFFF;
            internal const ushort Unmapped = 0xFFFF;
            internal const uint EntrySize = sizeof(ushort);
            internal const uint IOEntriesCount = 3072;
            internal const uint EAEntriesCount = 512;
            internal const uint TableByteSize = (IOEntriesCount + EAEntriesCount) * EntrySize;

            // Actual struct is only 2 pointers
            internal BigEndianGuestPtr<BigEndian<ushort>> IOTableAddress { get; init; }   // [EA] -> IO
            internal BigEndianGuestPtr<BigEndian<ushort>> EATableAddress { get; init; }   // [IO] -> EA
            
            // Helpers
            internal readonly void MapEAIO(MemoryManager memoryManager, uint ea, uint io)
            {
                ushort ioPage = (ushort)(io >> PageShift);
                ushort eaPage = (ushort)(ea >> PageShift);

                // Map IO to EA
                GuestPtr<BigEndian<ushort>> eaEntry = GetPageAddressInTable(EATableAddress, ioPage);
                memoryManager.Write<BigEndian<ushort>>(eaEntry, eaPage);

                // Map EA to IO
                GuestPtr<BigEndian<ushort>> ioEntry = GetPageAddressInTable(IOTableAddress, eaPage);
                memoryManager.Write<BigEndian<ushort>>(ioEntry, ioPage);
            }

            internal readonly bool IsIOMapped(MemoryManager memoryManager, uint io)
            {
                ushort ioPage = (ushort)(io >> PageShift);
                return GetMappedPage(memoryManager, EATableAddress, ioPage) != Unmapped;
            }

            internal readonly bool IsEAMapped(MemoryManager memoryManager, uint ea)
            {
                uint eaPage = ea >> PageShift;
                return GetMappedPage(memoryManager, IOTableAddress, eaPage) != Unmapped;
            }

            internal readonly uint IOToEA(MemoryManager memoryManager, uint io) => GetMappedAddress(memoryManager, EATableAddress, io);

            internal readonly uint EAToIO(MemoryManager memoryManager, uint ea) => GetMappedAddress(memoryManager, IOTableAddress, ea);

            private static uint GetMappedAddress(MemoryManager memoryManager, BigEndianGuestPtr<BigEndian<ushort>> table, uint address)
            {
                uint pageIndex = address >> PageShift;
                uint mappedPage = GetMappedPage(memoryManager, table, pageIndex);
                return (mappedPage << PageShift) | (address & PageMask);
            }

            private static ushort GetMappedPage(MemoryManager memoryManager, BigEndianGuestPtr<BigEndian<ushort>> table, uint page)
            {
                uint address = GetPageAddressInTable(table, page);
                return memoryManager.Read<BigEndian<ushort>>(address);
            }

            private static uint GetPageAddressInTable(BigEndianGuestPtr<BigEndian<ushort>> table, uint page) => table + (page * EntrySize);

            internal readonly uint FindUnmappedIOPages(MemoryManager memoryManager, uint count)
            {
                int freeCount = 0;

                for (uint i = 0; i < EAEntriesCount; i++)
                {
                    uint page = i << PageShift;

                    if (!IsIOMapped(memoryManager, page))
                    {
                        freeCount++;

                        if (freeCount == count)
                        {
                            return i - count + 1;
                        }
                    }
                    else
                    {
                        freeCount = 0;
                    }
                }

                throw new Exception($"Cannot find {count} of unmapped pages");
            }
        }
    }
}