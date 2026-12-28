using PS3Sharp.Cell;
using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Syscall
{
    internal sealed class SysMemory
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct SysMemoryInfo : IPS3Struct
        {
            internal BigEndian<uint> TotalUserMemory;
            internal BigEndian<uint> AvailableUserMemory;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct SysPageAttribute : IPS3Struct
        {
            internal BigEndian<ulong> Attribute;
            internal BigEndian<ulong> AccessRight;
            internal BigEndian<uint> PageSize;
            internal BigEndian<uint> Pad;
        }

        // Flags
        private const ulong SysMemoryPageSize4k = 0x100;
        private const ulong SysMemoryPageSize64k = 0x200;
        private const ulong SysMemoryPageSize1m = 0x400;
        private const ulong SysMemoryPageSizeMask = 0xF00;

        private readonly MemoryManager _memoryManager;

        internal SysMemory(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal ulong SysMemoryAllocate(PpuThread ppu)
        {
            ulong size = ppu.ReadArg<ulong>(Arg0);
            ulong flags = ppu.ReadArg<ulong>(Arg1);
            GuestVoidPtr addressPtr = ppu.ReadArg<GuestVoidPtr>(Arg2);

            uint alignment = (uint)GetAlignment(flags);

            if (size == 0 || (size % alignment != 0))
            {
                return CellEAlign;
            }

            if (alignment == 0)
            {
                return CellEInval;
            }

            MemoryManager.MemoryBlock block = _memoryManager.Allocator.AllocateHeapMemory((uint)size, alignment);
            _memoryManager.Write<BigEndian<uint>>(addressPtr, block.VirtualAddress);

            Console.WriteLine($"[SysMemory] SysMemoryAllocate: size = 0x{size:X8}, flags = 0x{flags:X16}");
            return CellOk;
        }

        internal ulong SysMemoryFree(PpuThread ppu)
        {
            GuestVoidPtr ptr = ppu.ReadArg<GuestVoidPtr>(Arg0);

            if (!ptr.IsNullPtr)
            {
                _memoryManager.Allocator.FreeByVirtualAddress(ptr);
            }

            Console.WriteLine($"[SysMemory] SysMemoryFree");
            return CellOk;
        }

        internal ulong SysMemoryGetUserMemorySize(PpuThread ppu)
        {
            GuestPtr<SysMemoryInfo> memory_info_ptr = ppu.ReadArg<GuestPtr<SysMemoryInfo>>(Arg0);

            uint totalSize = MemoryConstants.RamSize;

            SysMemoryInfo info = new()
            {
                TotalUserMemory = totalSize,
                AvailableUserMemory = totalSize //stub
            };

            _memoryManager.Write(memory_info_ptr, info);

            Console.WriteLine($"[SysMemory] SysMemoryGetUserMemorySize");
            return CellOk;
        }

        internal ulong SysMemoryGetPageAttribute(PpuThread ppu)
        {
            GuestVoidPtr address = ppu.ReadArg<GuestVoidPtr>(Arg0);
            GuestPtr<SysPageAttribute> attributePtr = ppu.ReadArg<GuestPtr<SysPageAttribute>>(Arg1);

            bool isStack = address >> 28 == ppu.Stack >> 28;

            SysPageAttribute attribute = new()
            {
                Attribute = 0x40000,                    // SYS_MEMORY_PROT_READ_WRITE
                AccessRight = isStack ? 0x8U : 0xFU,    // SYS_MEMORY_ACCESS_RIGHT_PPU_THR : SYS_MEMORY_ACCESS_RIGHT_ANY
                PageSize = isStack ? 4096U : 0x100000U,
                Pad = 0
            };

            // TODO: Report actual page size and access right for non stack

            _memoryManager.Write(attributePtr, attribute);

            Console.WriteLine($"[SysMemory] SysMemoryGetPageAttribute: 0x{address:X8}");
            return CellOk;
        }

        private static ulong GetAlignment(ulong flags)
        {
            if (flags == SysMemoryPageSize1m || flags == 0)
            {
                return 0x100000;
            }

            if (flags == SysMemoryPageSize64k)
            {
                return 0x10000;
            }

            return 0;
        }
    }
}