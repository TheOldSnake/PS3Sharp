using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Numerics;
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
        internal uint BufferAddress { get; set; }                 // Index list address
        internal IndexArrayType Type { get; set; }                // Index list element type
        internal int TotalElements { get; private set; }
        internal ScratchBuffer ScratchBuffer = new();

        internal RsxIndexArray(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        // I don't like passing the Queue here
        internal uint SetupIndexArray(Queue<BigEndian<uint>> param)
        {
            uint max = 0;

            switch (Type)
            {
                case IndexArrayType.IndexArrayI16:
                    DecodeAndFill<ushort>(param);
                    max = GetMax<ushort>();
                    break;

                case IndexArrayType.IndexArrayI32: // TODO

                default:
                    throw new Exception($"[TODO] Unimplemented IndexArrayType: {Type}");
            }

            return max;
        }

        internal T GetMax<T>() where T : unmanaged, INumber<T>
        {
            Span<T> buffer = ScratchBuffer.GetLastRequestedBuffer<T>();
            T max = buffer[0];

            for (int i = 0; i < buffer.Length; i++)
            {
                if (buffer[i] > max)
                {
                    max = buffer[i];
                }
            }

            return max;
        }

        internal Span<byte> GetLastScratchData()
        {
            return ScratchBuffer.GetLastRequestedBuffer<byte>();
        }

        internal void Reset()
        {
            TotalElements = 0;
        }

        private void DecodeAndFill<T>(Queue<BigEndian<uint>> param) where T : unmanaged, INumber<T>
        {
            while (param.Count > 0)
            {
                uint info = param.Dequeue();
                uint startIndex = info & 0xFFFFFF;
                uint indicesCount = (info >> 24) + 1;
                FillIndexList<T>(startIndex, indicesCount);
            }
        }

        private void FillIndexList<T>(uint indexStart, uint indicesCount) where T : unmanaged, INumber<T>
        {
            uint sizeOfT = (uint)Unsafe.SizeOf<T>();
            int previousTotal = TotalElements;
            uint currentAddress = BufferAddress + (indexStart * sizeOfT);

            // This is to append data to the buffer without overwriting - we need a better way.
            int newTotal = previousTotal + (int)indicesCount;
            Span<T> buffer = ScratchBuffer.RequestBuffer<T>(newTotal).Slice(previousTotal);

            // Note: We can't use MemoryManager.ReadBufferFromVirtualMemory because it does not handle endianness

            for (uint i = 0; i < buffer.Length; i++)
            {
                buffer[(int)i] = _memoryManager.Read<BigEndian<T>>(currentAddress);
                currentAddress += sizeOfT;
            }

            TotalElements = newTotal;
        }
    }
}
