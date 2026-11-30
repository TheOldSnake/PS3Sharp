namespace PS3Sharp.GuestMemory
{
    internal sealed unsafe partial class MemoryManager
    {
        internal readonly struct MemoryBlock
        {
            internal readonly uint Handle { get; }
            internal readonly uint VirtualAddress { get; }
            internal readonly uint Size { get; }
            internal readonly uint End => VirtualAddress + Size;
            internal readonly void* NativeAddress { get; }

            internal MemoryBlock(uint handle, uint virtualAddress, uint size, void* nativeAddress)
            {
                Handle = handle;
                VirtualAddress = virtualAddress;
                Size = size;
                NativeAddress = nativeAddress;
            }
        }
    }
}