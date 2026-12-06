using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.IO.Hashing;
using System.Net;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxVertexBuffer
    {
        internal readonly record struct VertexCacheKey
        {
            internal readonly uint Address { get; init; }
            internal readonly VertexFormatType Type { get; init; }
            internal readonly uint NumberOfElements { get; init; }
            internal readonly uint Stride { get; init; }
            internal readonly ulong Hash { get; init; }
        }

        internal enum VertexFormatType : int
        {
            Undefined = 0,
            NormalizedSigned16 = 1,
            Float32 = 2,
            Float16 = 3,
            NormalizedUnsigned8 = 4,
            Signed16 = 5,
            Compressed32 = 6,
            Unsigned8 = 7
        }

        private readonly MemoryManager _memoryManager;

        // Attributes 
        internal bool IsEnabled { get; set; }
        internal uint BufferAddress { get; set; }
        internal VertexFormatType AttribType { get; set; }
        internal uint NumberOfElements { get; set; }
        internal uint Stride { get; set; }
        internal bool IsNormalized { get; set; }
        internal bool IsCompressed => AttribType == VertexFormatType.Compressed32;

        // Immediate data is currently only for floats
        internal List<float> ImmediateData { get; } = [];
        internal Span<float> ImmediateDataSpan => CollectionsMarshal.AsSpan(ImmediateData);
        internal bool HasImmediateData => ImmediateData.Count > 0;

        // Scratch buffer to hold data
        internal ScratchBuffer ScratchBuffer { get; } = new ScratchBuffer();
        internal VertexCacheKey CacheKey { get; private set; }

        internal RsxVertexBuffer(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal Span<T> GetScratchData<T>(int elementsCount) where T : unmanaged
        {
            Span<T> data = ScratchBuffer.RequestBuffer<T>(elementsCount);
            return data;
        }

        internal Span<byte> GetLastScratchData()
        {
            return ScratchBuffer.GetLastRequestedBuffer<byte>();
        }

        internal void FetchVertexData(uint vertexCount, uint startOffset)
        {
            if (AttribType == VertexFormatType.Compressed32)
            {
                FetchCompressedVertexBufferData(vertexCount, startOffset);
                return;
            }

            switch (AttribType)
            {
                case VertexFormatType.NormalizedSigned16:
                case VertexFormatType.Float16:
                case VertexFormatType.Signed16:
                    FetchVertexBufferData<ushort>(vertexCount, startOffset);
                    break;

                case VertexFormatType.Float32:
                    FetchVertexBufferData<float>(vertexCount, startOffset);
                    break;

                case VertexFormatType.NormalizedUnsigned8:
                case VertexFormatType.Unsigned8:
                    FetchVertexBufferData<byte>(vertexCount, startOffset);
                    break;

                case VertexFormatType.Undefined:
                    throw new InvalidOperationException($"[RSX] Undefined AttribType");

                default:
                    throw new NotImplementedException($"[RSX] Unhandled AttribType: {AttribType}");
            }
        }

        internal void UpdateHashKey()
        {
            Span<byte> data = GetLastScratchData();
            CacheKey = new()
            {
                Address = BufferAddress,
                Type = AttribType,
                NumberOfElements = NumberOfElements,
                Stride = Stride,
                Hash = XxHash3.HashToUInt64(data)
            };
        }

        private void FetchVertexBufferData<T>(uint vertexCount, uint startOffset) where T : unmanaged
        {
            uint bufferAddress = BufferAddress;
            uint elementsPerUnitCount = NumberOfElements;
            uint stride = Stride;

            uint sizeOfT = (uint)Unsafe.SizeOf<T>();

            //Should never happen
            if (stride < (ulong)elementsPerUnitCount * sizeOfT)
            {
                throw new Exception($"Invalid Stride: {stride}");
            }

            bufferAddress += (startOffset * stride);     // advance by the start amount of verts
            int totalElements = (int)(vertexCount * elementsPerUnitCount);

            // Write into a span over the scratch buffer
            Span<T> vertexData = GetScratchData<T>(totalElements);

            // Fill in the data
            for (uint dataIndex = 0; dataIndex < vertexCount; dataIndex++)
            {
                uint dataMemoryOffset = dataIndex * stride;
                uint dataBaseIndex = dataIndex * elementsPerUnitCount;

                for (uint element = 0; element < elementsPerUnitCount; element++)
                {
                    uint address = bufferAddress + dataMemoryOffset + (element * sizeOfT);
                    T data = _memoryManager.Read<BigEndian<T>>(address);
                    vertexData[(int)(dataBaseIndex + element)] = data;
                }
            }
        }

        private void FetchCompressedVertexBufferData(uint vertexCount, uint startOffset)
        {
            uint bufferAddress = BufferAddress;
            uint elementsPerVertex = NumberOfElements;
            uint stride = Stride;

            if (elementsPerVertex != 1)
            {
                throw new InvalidOperationException($"Unexpected number of elements for CMP32: {elementsPerVertex}");
            }

            bufferAddress += startOffset * stride;     // advance by the start amount of verts
            int totalElements = (int)vertexCount;

            // Write into a span over the scratch buffer
            Span<uint> vertexData = GetScratchData<uint>(totalElements);

            // Fill in the data
            int dataIndex = 0;

            for (uint vertex = 0; vertex < vertexCount; vertex++)
            {
                uint address = bufferAddress + (vertex * stride);
                uint data = _memoryManager.Read<BigEndian<uint>>(address);
                vertexData[dataIndex++] = data;
            }
        }

        internal void PrintInfo(int location)
        { 
            string inputName = VertexShaderGenerator.InputNames[location];
            Console.WriteLine($"[RSX] Setting up vertex buffer {location} ({inputName}) - type = {AttribType}, address = 0x{BufferAddress:X8}, n_elements = {NumberOfElements}, stride = {Stride}");
        }
    }
}
