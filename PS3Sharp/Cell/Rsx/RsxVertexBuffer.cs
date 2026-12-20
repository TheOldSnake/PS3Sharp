using PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.IO.Hashing;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxVertexBuffer
    {
        // Dictionary key
        internal readonly record struct VertexCacheKey(uint Address, GcmVertexFormat Type, uint NumberOfElements, uint Stride, ulong Hash);

        private readonly MemoryManager _memoryManager;

        // Data buffer
        private byte[] _data = new byte[4 * 1024];
        private int _lastSize;

        // Attributes 
        internal bool IsEnabled { get; set; }
        internal uint BufferAddress { get; set; }
        internal GcmVertexFormat AttribType { get; set; }
        internal uint NumberOfElements { get; set; }
        internal uint Stride { get; set; }
        internal bool IsNormalized { get; set; }
        internal bool IsCompressed => AttribType == GcmVertexFormat.Compressed32;

        // This will return the last vertex data if no fetch happened
        internal ReadOnlySpan<byte> Data => _data.AsSpan(0, _lastSize);                              

        // Immediate data is currently only for floats
        internal List<float> ImmediateData { get; } = [];
        internal Span<float> ImmediateDataSpan => CollectionsMarshal.AsSpan(ImmediateData);
        internal bool HasImmediateData => ImmediateData.Count > 0;

        internal VertexCacheKey CacheKey { get; private set; }

        internal RsxVertexBuffer(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal void FetchVertexData(uint vertexCount, uint startOffset)
        {
            if (AttribType == GcmVertexFormat.Compressed32)
            {
                FetchCompressedVertexBufferData(vertexCount, startOffset);
            }
            else
            {
                switch (AttribType)
                {
                    case GcmVertexFormat.NormalizedSigned16:
                    case GcmVertexFormat.Float16:
                    case GcmVertexFormat.Signed16:
                        FetchVertexBufferData<ushort>(vertexCount, startOffset);
                        break;

                    case GcmVertexFormat.Float32:
                        FetchVertexBufferData<float>(vertexCount, startOffset);
                        break;

                    case GcmVertexFormat.NormalizedUnsigned8:
                    case GcmVertexFormat.Unsigned8:
                        FetchVertexBufferData<byte>(vertexCount, startOffset);
                        break;

                    case GcmVertexFormat.Undefined:
                        throw new InvalidOperationException($"[RSX] Undefined AttribType");

                    default:
                        throw new NotImplementedException($"[RSX] Unhandled AttribType: {AttribType}");
                }
            }

            UpdateHashKey(Data);
        }

        private int GetVertexTypeSize()
        {
            return AttribType switch
            {
                GcmVertexFormat.NormalizedSigned16 => 2,
                GcmVertexFormat.Float32 => 4,
                GcmVertexFormat.Float16 => 2,
                GcmVertexFormat.NormalizedUnsigned8 => 1,
                GcmVertexFormat.Signed16 => 2,
                GcmVertexFormat.Compressed32 => 4,
                GcmVertexFormat.Unsigned8 => 1,

                GcmVertexFormat.Undefined => throw new InvalidOperationException($"[RSX] Undefined AttribType"),
                _=> throw new NotImplementedException($"[RSX] Unhandled AttribType: {AttribType}"),
            };
        }

        private void UpdateHashKey(ReadOnlySpan<byte> data)
        {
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
            uint vertexElementsCount = NumberOfElements;
            uint stride = Stride;

            // Size check & update
            int size = (int)(NumberOfElements * vertexCount * GetVertexTypeSize());
            _lastSize = size;

            if (size > _data.Length)
            {
                Array.Resize(ref _data, size);
            }

            // Advance the start by the offset
            bufferAddress += startOffset * stride;

            // Fill in the data
            Span<byte> buffer = _data.AsSpan(0, size);
            int typeSize = GetVertexTypeSize();
            int currentIndex = 0;

            for (uint vertex = 0; vertex < vertexCount; vertex++)
            {
                uint vertexDataAddress = bufferAddress + (vertex * stride);
                for (uint vertexElement = 0; vertexElement < vertexElementsCount; vertexElement++)
                {
                    T data = _memoryManager.Read<BigEndian<T>>(vertexDataAddress);
                    Unsafe.WriteUnaligned(ref buffer[currentIndex], data);

                    vertexDataAddress += (uint)typeSize;
                    currentIndex += typeSize;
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

            // Size check & update
            int size = (int)(vertexCount * GetVertexTypeSize());
            _lastSize = size;

            if (size > _data.Length) 
            {
                Array.Resize(ref _data, size);
            }

            // Advance the start by the offset
            bufferAddress += startOffset * stride;

            // Fill in the data
            Span<byte> buffer = _data.AsSpan(0, size);
            int currentIndex = 0;

            for (uint vertex = 0; vertex < vertexCount; vertex++)
            {
                uint vertexAddress = bufferAddress + (vertex * stride);
                uint data = _memoryManager.Read<BigEndian<uint>>(vertexAddress);
                Unsafe.WriteUnaligned(ref buffer[currentIndex], data);
                currentIndex += 4;
            }
        }

        internal void PrintInfo(int location)
        { 
            string inputName = VertexShaderGenerator.InputNames[location];
            Console.WriteLine($"[RSX] Setting up vertex buffer {location} ({inputName}) - type = {AttribType}, address = 0x{BufferAddress:X8}, n_elements = {NumberOfElements}, stride = {Stride}");
        }
    }
}
