using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Runtime.CompilerServices;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxIndexArray
    {
        internal enum IndexArrayType : int
        {
            IndexArrayI32 = 0,
            IndexArrayI16 = 1
        }

        private readonly MemoryManager _memoryManager;

        // Data buffer
        private byte[] _data = new byte[4 * 1024];
        private int _lastSize;

        internal uint BufferAddress { get; set; }                 // Index list address
        internal IndexArrayType Type { get; set; }                // Index list element type
        internal int ElementCount { get; private set; }           // Current element count
        internal uint MaxElement { get; private set; }            // Max element

        // This will return the last index array data if no fetch happened
        internal ReadOnlySpan<byte> Data => _data.AsSpan(0, _lastSize);

        internal RsxIndexArray(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal void Reset()
        {
            _lastSize = 0;
            ElementCount = 0;
            MaxElement = 0;
        }

        internal void AppendIndexArray(uint indexStart, uint indicesCount)
        {
            uint currentAddress = BufferAddress;
            int elementSize = GetIndexElementSize();      
            int byteSize = (int)indicesCount * elementSize;

            // Size check (for appending data)
            int required = byteSize + _lastSize;
            if (required > _data.Length)
            {
                Array.Resize(ref _data, required);
            }

            // Advance the start by the offset
            currentAddress += indexStart * (uint)elementSize;

            // Append the data
            Span<byte> buffer = _data.AsSpan(_lastSize, byteSize);
            int destIndex = 0;

            for (int index = 0; index < indicesCount; index++)
            {
                uint data = ReadData(currentAddress);
                Unsafe.WriteUnaligned(ref buffer[destIndex], data);
                MaxElement = uint.Max(data, MaxElement);

                currentAddress += (uint)elementSize;
                destIndex += elementSize;
            }

            // Size update
            _lastSize = required;
            ElementCount += (int)indicesCount;
        }

        private int GetIndexElementSize()
        {
            return Type switch
            {
                IndexArrayType.IndexArrayI32 => 4,
                IndexArrayType.IndexArrayI16 => 2,
                _ => throw new InvalidOperationException($"Invalid IndexArrayType: {Type}"),
            };
        }

        private uint ReadData(uint address)
        {
            return Type switch
            {
                IndexArrayType.IndexArrayI32 => (uint)_memoryManager.Read<BigEndian<uint>>(address),
                IndexArrayType.IndexArrayI16 => _memoryManager.Read<BigEndian<ushort>>(address),
                _ => throw new InvalidOperationException($"Invalid IndexArrayType: {Type}"),
            };
        }
    }
}
