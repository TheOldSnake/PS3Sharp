using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Net;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Syscall
{
    internal sealed class SysMMapper
    {
        private readonly struct ReservedMemory
        {
            internal readonly uint Address { get; }
            internal readonly uint Size { get; }
            internal readonly uint End => Address + Size;

            internal ReservedMemory(uint address, uint size)
            {
                Address = address;
                Size = size;
            }

            internal bool Contains(uint address, uint size) => address >= Address && (address + size) < End;
        };

        private struct SharedMemory
        {
            internal readonly uint Handle { get; }
            internal readonly uint Size { get; }
            internal bool IsMapped { get; set; }
            internal uint MappedAddress { get; set; }
            internal readonly uint End => MappedAddress + Size;

            internal SharedMemory(uint handle, uint size)
            {
                Handle = handle;
                Size = size;
            }
        };

        private readonly MemoryManager _memoryManager;
        private readonly List<ReservedMemory> _reservedMemory = [];
        private readonly List<SharedMemory> _sharedMemory = [];
        private readonly Lock _lock = new();    // TODO

        internal SysMMapper(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal ulong SysMMapperFreeSharedMemory(PpuThread ppu)
        {
            uint handle = ppu.ReadArg<uint>(Arg0);

            if (handle == 0)
            {
                return CellOk;
            }

            if (!TryGetSharedMemory(handle, out SharedMemory sharedMemory))
            {
                Console.WriteLine($"[SysMMapper] SysMMapperFreeSharedMemory: handle = 0x{handle:X} failed with CellESrch");
                return CellESrch;
            }

            // Free
            _memoryManager.Allocator.FreeByVirtualAddress(sharedMemory.MappedAddress);
            _sharedMemory.Remove(sharedMemory);

            Console.WriteLine($"[SysMMapper] SysMMapperFreeSharedMemory: handle = 0x{handle:X}");
            return CellOk;
        }

        internal ulong SysMMapperAllocateAddress(PpuThread ppu)
        {
            uint size = ppu.ReadArg<uint>(Arg0);
            ulong flags = ppu.ReadArg<ulong>(Arg1);
            uint alignment = ppu.ReadArg<uint>(Arg2);
            GuestPtr<BigEndian<uint>> addressPtr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg3);

            // Workaround for PSL1GHT
            if (alignment == 0)
            {
                alignment = 0x10000000;
            }

            // Reserve memory
            uint memory = _memoryManager.Allocator.ReserveHeapMemory(size, alignment);
            _memoryManager.Write<BigEndian<uint>>(addressPtr.Address, memory);

            ReservedMemory reservedMemory = new(memory, size);
            _reservedMemory.Add(reservedMemory);

            Console.WriteLine($"[SysMMapper] SysMMapperAllocateAddress: size = 0x{size:X8}, flags = 0x{flags:X16}, alignment = 0x{alignment:X16} - memory: 0x{memory:X}");
            return CellOk;
        }

        internal ulong SysMMapperFreeAddress(PpuThread ppu)
        {
            GuestVoidPtr address = ppu.ReadArg<GuestVoidPtr>(Arg0);

            if (address < 0x20000000 || address >= 0xC0000000 || !TryGetReservedMemory(address, out ReservedMemory reservedMemory))
            {
                Console.WriteLine($"[SysMMapper] SysMMapperFreeAddress: address = 0x{address:X} failed with CellEInval");
                return CellEInval;
            }

            // Unreserve
            _reservedMemory.Remove(reservedMemory);
            Console.WriteLine($"[SysMMapper] SysMMapperFreeAddress: 0x{address:X8}");

            // Ensure no mapped shared memory exists that points to this address
            if(TryGetSharedMemoryByAddress(address, out SharedMemory sharedMemory) && sharedMemory.IsMapped)
            {
                throw new InvalidOperationException($"[SysMMapper] SysMMapperFreeAddress: Unexpected free address with shared memory still mapped");
            }

            // If an allocated block still somehow exists call free
            if (_memoryManager.Allocator.TryGetBlockByAddress(address, out _))
            {
                _memoryManager.Allocator.FreeByVirtualAddress(address);
                Console.WriteLine($"[SysMMapper] SysMMapperFreeAddress: 0x{address:X8} -- force free");
            }

            return CellOk;
        }

        internal ulong SysMMapperAllocateSharedMemory(PpuThread ppu)
        {
            ulong ipcKey = ppu.ReadArg<ulong>(Arg0);
            ulong size = ppu.ReadArg<ulong>(Arg1);
            ulong flags = ppu.ReadArg<ulong>(Arg2);
            GuestPtr<BigEndian<uint>> handlePtr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg3);

            uint handle = _memoryManager.GetHandle();
            _memoryManager.Write<BigEndian<uint>>(handlePtr, handle);

            SharedMemory sharedMemory = new(handle, (uint)size);
            _sharedMemory.Add(sharedMemory);
            SortSharedMemory();

            Console.WriteLine($"[SysMMapper] SysMMapperAllocateSharedMemory: ID = 0x{handle:X} size = 0x{size:X}");
            return CellOk;
        }

        internal ulong SysMMapperMapSharedMemory(PpuThread ppu)
        {
            GuestVoidPtr address = ppu.ReadArg<GuestVoidPtr>(Arg0);
            uint handle = ppu.ReadArg<uint>(Arg1);
            ulong flags = ppu.ReadArg<ulong>(Arg2);

            // I am assuming that we always map from a reserved space by SysMMapperAllocateAddress

            // Get shared memory
            if (!TryGetSharedMemory(handle, out SharedMemory sharedMemory))
            {
                Console.WriteLine($"[SysMMapper] SysMMapperMapSharedMemory: handle = 0x{handle:X} failed with CellEInval");
                return CellEInval;
            }

            // Ensure memory was reserved
            if (!IsReservedAddress(address, sharedMemory.Size))
            {
                throw new InvalidOperationException($"[SysMMapper] Memory range was not reserved: (0x{address:X8}, 0x{sharedMemory.Size:X})");
            }

            // Allocate actual memory
            _memoryManager.Allocator.AllocateVirtualAddress(address, sharedMemory.Size);

            SetSharedMemoryMapping(sharedMemory, address);

            Console.WriteLine($"[SysMMapper] SysMMapperMapSharedMemory: ID = 0x{handle:X} address = 0x{address:X}");
            return CellOk;
        }

        internal ulong SysMMapperUnmapSharedMemory(PpuThread ppu)
        {
            GuestVoidPtr address = ppu.ReadArg<GuestVoidPtr>(Arg0);
            GuestPtr<BigEndian<uint>> handlePtr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg1);

            // Search for the shared memory by address
            if (!TryGetSharedMemoryByAddress(address, out SharedMemory sharedMemory) || address == 0)
            {
                Console.WriteLine($"[SysMMapper] SysMMapperUnmapSharedMemory: address = 0x{address:X} failed with CellEInval");
                return CellEInval;
            }

            UnsetSharedMemoryMapping(sharedMemory);
            _memoryManager.Write<BigEndian<uint>>(handlePtr, sharedMemory.Handle);

            Console.WriteLine($"[SysMMapper] SysMMapperUnmapSharedMemory: address = 0x{address:X} out ID = 0x{sharedMemory.Handle:X}");
            return CellOk;
        }

        internal ulong SysMMapperSearchAndMap(PpuThread ppu)
        {
            GuestVoidPtr startAddress = ppu.ReadArg<GuestVoidPtr>(Arg0);
            uint handle = ppu.ReadArg<uint>(Arg1);
            ulong flags = ppu.ReadArg<ulong>(Arg2);
            GuestVoidPtr addressPtr = ppu.ReadArg<GuestVoidPtr>(Arg3);

            if (!TryGetSharedMemory(handle, out SharedMemory sharedMemory) || startAddress == 0)
            {
                Console.WriteLine($"[SysMMapper] SysMMapperSearchAndMap: handle = 0x{handle:X} startAddress = 0x{startAddress:X8} failed with CellEInval");
                return CellEInval;
            }

            // Find an address to map and allocate immediately
            uint destination = FindUnmappedAddress(startAddress, sharedMemory.Size);
            _memoryManager.Allocator.AllocateVirtualAddress(destination, sharedMemory.Size);

            // Write the dest address
            _memoryManager.Write<BigEndian<uint>>(addressPtr, destination);

            // Update the shared memory list
            SetSharedMemoryMapping(sharedMemory, destination);

            Console.WriteLine($"[SysMMapper] SysMMapperSearchAndMap: startAddress = 0x{startAddress:X8}, handle = 0x{handle:X8}, flags = 0x{flags:X16} found: 0x{destination:X8}");
            return CellOk;
        }

        private uint FindUnmappedAddress(uint startAddress, uint size)
        {
            // Try to find a reserved but unmapped address
            uint currentAddress = startAddress;

            // Ensure that the list is sorted
            SortSharedMemory();

            foreach (SharedMemory sharedMemory in _sharedMemory)
            {
                if (sharedMemory.IsMapped)
                {
                    if (currentAddress + size <= sharedMemory.MappedAddress)
                    {
                        return currentAddress;
                    }

                    if (currentAddress < sharedMemory.End)
                    {
                        currentAddress = sharedMemory.End;
                    }
                }
            }

            // Ensure that we are still in a reserved range
            if (!IsReservedAddress(currentAddress, size))
            {
                throw new InvalidOperationException($"[SysMMapper] Failed to find unmapped address");
            }

            return currentAddress;
        }

        private bool TryGetSharedMemoryByAddress(GuestVoidPtr address, out SharedMemory sharedMemory)
        {
            for (int i = 0; i < _sharedMemory.Count; i++)
            {
                if (_sharedMemory[i].MappedAddress == address)
                {
                    sharedMemory = _sharedMemory[i];
                    return true;
                }
            }

            sharedMemory = default;
            return false;
        }

        private bool TryGetSharedMemory(uint sharedMemoryHandle, out SharedMemory sharedMemory)
        {
            foreach (SharedMemory memory in _sharedMemory)
            {
                if (memory.Handle == sharedMemoryHandle)
                {
                    sharedMemory = memory;
                    return true;
                }
            }

            sharedMemory = default;
            return false;
        }

        private bool TryGetReservedMemory(uint address, out ReservedMemory reservedMemory)
        {
            foreach (ReservedMemory memory in _reservedMemory)
            {
                if (memory.Address == address)
                {
                    reservedMemory = memory;
                    return true;
                }
            }

            reservedMemory = default;
            return false;
        }

        private bool IsReservedAddress(uint address, uint size)
        {
            foreach (ReservedMemory memory in _reservedMemory)
            {
                if (memory.Contains(address, size))
                {
                    return true;
                }
            }

            return false;
        }

        private void SetSharedMemoryMapping(SharedMemory sharedMemory, uint address)
        {
            _sharedMemory.Remove(sharedMemory);
            sharedMemory.IsMapped = true;
            sharedMemory.MappedAddress = address;
            _sharedMemory.Add(sharedMemory);
            SortSharedMemory();
        }

        private void UnsetSharedMemoryMapping(SharedMemory sharedMemory)
        {
            _sharedMemory.Remove(sharedMemory);
            sharedMemory.IsMapped = false;
            _sharedMemory.Add(sharedMemory);
            SortSharedMemory();
        }

        private void SortSharedMemory()
        {
            _sharedMemory.Sort((a, b) => a.MappedAddress.CompareTo(b.MappedAddress));
        }
    }
}
