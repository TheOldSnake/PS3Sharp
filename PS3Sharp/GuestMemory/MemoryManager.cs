using PS3Sharp.Common;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

namespace PS3Sharp.GuestMemory
{
    internal sealed unsafe partial class MemoryManager : IDisposable
    {
        // Memory lock for operations that require synchronization
        private readonly Lock _memoryLock = new();

        // Seperate list of reservation keys (thread IDs), which makes iterating the dictionary easier
        private readonly List<uint> _reservationKeys = [];
        private readonly Dictionary<uint, MemoryReservation> _currentReservations = [];

        // Tls image data (should probably move it somewhere else)
        private byte[]? _tlsData;

        // Memory allocator
        internal MemoryAllocator Allocator { get; }

        internal MemoryManager()
        {
            Allocator = new MemoryAllocator(_memoryLock);
        }

        internal uint GetHandle() => Allocator.CreateHandle();

        /// <summary>
        /// Converts a guest pointer to a native pointer to <typeparamref name="T"/>.
        /// </summary>
        /// <remarks>
        /// <para> Access must be in unsafe context.</para>
        /// <para> Accessing uncommitted guest memory pages intentionally causes a memory access violation.</para>
        /// </remarks>
        internal unsafe T* GetPtr<T>(GuestPtr<T> ptr) where T : unmanaged
        {
            return (T*)GetNativeAddress(ptr.Address);
        }

        /// <summary>
        /// Writes a value of type <typeparamref name="T"/> to guest memory.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void Write<T>(uint virtualAddress, in T value) where T : unmanaged
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                void* address = GetNativeAddress(virtualAddress);
                Unsafe.WriteUnaligned(address, value);
            }
        }

        /// <summary>
        /// Reads a value of type <typeparamref name="T"/> from guest memory.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal T Read<T>(uint virtualAddress) where T : unmanaged
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                void* address = GetNativeAddress(virtualAddress);
                return Unsafe.ReadUnaligned<T>(address);
            }
        }

        /// <summary>
        /// Reads a value of type <typeparamref name="T"/> from guest memory, and reserves the address.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal T LoadAndReserve<T>(uint virtualAddress, uint threadId) where T : unmanaged
        {
            using (_memoryLock.EnterScope())
            {
                ReserveAddress(virtualAddress, sizeof(T), threadId);
                T value = Read<T>(virtualAddress);
                return value;
            }
        }

        /// <summary>
        /// Reads a byte span from guest memory, and reserves the address.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void LoadAndReserve(uint virtualAddress, uint threadId, Span<byte> destination, ManualResetEventSlim lostReservationEvent)
        {
            using (_memoryLock.EnterScope())
            {
                ReserveAddress(virtualAddress, destination.Length, threadId, lostReservationEvent);
                CopyBufferFromVirtualMemory(virtualAddress, destination);
            }
        }

        /// <summary>
        /// Conditionally writes a value of type <typeparamref name="T"/> to guest memory.
        /// </summary>
        /// <remarks>
        /// <para> Returns whether the write is successful.</para>
        /// <para> Reservation is always lost.</para>
        /// <para> Accessing uncommitted guest memory pages intentionally causes a memory access violation.</para>
        /// </remarks>
        internal bool StoreConditional<T>(uint virtualAddress, uint threadId, T value) where T : unmanaged
        {
            using (_memoryLock.EnterScope())
            {
                // Acquire reservation and only write if successful 
                bool ok = TryAccess(virtualAddress, sizeof(T), threadId);

                if (ok)
                {
                    Write(virtualAddress, value);
                }

                return ok;
            }
        }

        /// <summary>
        /// Conditionally writes a byte span to guest memory.
        /// </summary>
        /// <remarks>
        /// <para> Returns whether the write is successful.</para>
        /// <para> Reservation is always lost.</para>
        /// <para> Accessing uncommitted guest memory pages intentionally causes a memory access violation.</para>
        /// </remarks>
        internal bool StoreConditional(uint virtualAddress, uint threadId, ReadOnlySpan<byte> src)
        {
            using (_memoryLock.EnterScope())
            {
                // Acquire reservation and only write if successful 
                bool ok = TryAccess(virtualAddress, src.Length, threadId);

                if (ok)
                {
                    CopyBufferToVirtualMemory(src, virtualAddress);
                }

                return ok;
            }
        }

        internal void RegisterReservationKey(uint threadId)
        {
            using (_memoryLock.EnterScope())
            {
                // Register the thread id as a reservation key
                if (!_reservationKeys.Contains(threadId))
                {
                    _reservationKeys.Add(threadId);
                }
                else
                {
                    throw new InvalidOperationException($"Unexpected duplicate thread id key: 0x{threadId:X8}");
                }
            }
        }

        private void ReserveAddress(uint virtualAddress, int size, uint threadId, ManualResetEventSlim? lostReservationEvent = null)
        {
            MemoryReservation reservation = new(threadId, virtualAddress, (ulong)size, lostReservationEvent);

            using (_memoryLock.EnterScope())
            {
                _currentReservations[threadId] = reservation; // One reservation per thread, apprearently
            }
        }

        private bool TryAccess(uint virtualAddress, int size, uint threadId)
        {
            using (_memoryLock.EnterScope())
            {
                // Fail if no reservation exists for this thread
                if (!_currentReservations.TryGetValue(threadId, out MemoryReservation reservation))
                {
                    return false;
                }

                // Fail if the access is not within the reserved space
                if (!reservation.Contains(virtualAddress, (ulong)size))
                {
                    return false;
                }

                // Access is OK, invalidate all reservations that overlaps
                InvalidateReservations(virtualAddress, size);
                return true;
            }
        }

        internal void InvalidateReservations(uint virtualAddress, int size)
        {
            using (_memoryLock.EnterScope())
            {
                foreach (uint key in _reservationKeys)
                {
                    if (_currentReservations.TryGetValue(key, out MemoryReservation reservation))
                    {
                        if (reservation.OverlapsWith(virtualAddress, (ulong)size))
                        {
                            _currentReservations.Remove(key);
                            reservation.SetEvent();
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Copies the content of <typeparamref name="source"/> to guest memory at  <typeparamref name="destinationVirtualAddress"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void CopyBufferToVirtualMemory(ReadOnlySpan<byte> source, uint destinationVirtualAddress)
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                byte* nativeDestination = (byte*)GetNativeAddress(destinationVirtualAddress);
                Span<byte> destinationSpan = new(nativeDestination, source.Length);
                source.CopyTo(destinationSpan);
            }
        }

        /// <summary>
        /// Copies the content guest memory at <typeparamref name="sourceVirtualAddress"/> to <typeparamref name="destination"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void CopyBufferFromVirtualMemory(uint sourceVirtualAddress, Span<byte> destination)
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                byte* nativeSource = (byte*)GetNativeAddress(sourceVirtualAddress);
                Span<byte> sourceSpan = new(nativeSource, destination.Length);
                sourceSpan.CopyTo(destination);
            }
        }

        /// <summary>
        /// Copies the content guest memory at <typeparamref name="sourceVirtualAddress"/> to guest memory at <typeparamref name="destinationVirtualAddress"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void CopyVirtualMemory(uint sourceVirtualAddress, uint destinationVirtualAddress, int byteCount)
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                byte* nativeSource = (byte*)GetNativeAddress(sourceVirtualAddress);
                byte* nativeDestination = (byte*)GetNativeAddress(destinationVirtualAddress);

                Span<byte> sourceSpan = new(nativeSource, byteCount);
                Span<byte> destinationSpan = new(nativeDestination, byteCount);

                sourceSpan.CopyTo(destinationSpan);
            }
        }

        /// <summary>
        /// Fills a guest memory range of length <typeparamref name="byteCount"/> at <typeparamref name="virtualAddress"/> with <typeparamref name="value"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void ClearVirtualMemory(uint virtualAddress, int byteCount, byte value = 0)
        {
            unsafe
            {
                // SAFETY: The address space reservation remains alive for the lifetime of this MemoryManager.
                void* destination = GetNativeAddress(virtualAddress);
                Span<byte> destinationSpan = new(destination, byteCount);
                destinationSpan.Fill(value);
            }
        }

        /// <summary>
        /// Reads a string from guest memory at <typeparamref name="virtualAddress"/> of length <typeparamref name="length"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal string ReadString(uint virtualAddress, int length = -1)
        {
            byte* nativeAddress = (byte*)GetNativeAddress(virtualAddress);
            ReadOnlySpan<byte> text = length > 0 ? new ReadOnlySpan<byte>(nativeAddress, length) : MemoryMarshal.CreateReadOnlySpanFromNullTerminated(nativeAddress);
            return Encoding.UTF8.GetString(text);
        }

        /// <summary>
        /// Creates a byte Span over guest memory at <typeparamref name="virtualAddress"/> of length <typeparamref name="length"/>.
        /// </summary>
        /// <remarks>
        /// <para> Span access must be in unsafe context.</para>
        /// <para> Accessing uncommitted guest memory pages intentionally causes a memory access violation.</para>
        /// </remarks>
        internal unsafe Span<byte> CreateByteSpan(uint virtualAddress, int length)
        {
            byte* nativeAddress = (byte*)GetNativeAddress(virtualAddress);
            return new Span<byte>(nativeAddress, length);
        }

        /// <summary>
        /// Reads an array of <typeparamref name="T"/> of length <typeparamref name="length"/> from guest memory at <typeparamref name="virtualAddress"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal T[] ReadArray<T>(uint virtualAddress, int length) where T : unmanaged
        {
            T[] values = new T[length];

            Span<byte> asBytes = MemoryMarshal.Cast<T, byte>(values.AsSpan());
            CopyBufferFromVirtualMemory(virtualAddress, asBytes);

            return values;
        }

        /// <summary>
        /// Writes an array of <typeparamref name="T"/> to guest memory at <typeparamref name="virtualAddress"/>.
        /// </summary>
        /// <remarks>
        /// Accessing uncommitted guest memory pages intentionally causes a memory access violation.
        /// </remarks>
        internal void WriteArray<T>(uint virtualAddress, ReadOnlySpan<T> values) where T : unmanaged
        {
            ReadOnlySpan<byte> asBytes = MemoryMarshal.Cast<T, byte>(values);
            CopyBufferToVirtualMemory(asBytes, virtualAddress);
        }

        internal void SetTlsImage(byte[]? tls)
        {
            using (_memoryLock.EnterScope())
            {
                _tlsData = tls;
            }
        }

        internal MemoryBlock AllocateTlsBlock()
        {
            using (_memoryLock.EnterScope())
            {
                ArgumentNullException.ThrowIfNull(_tlsData, $"Tls data is null");

                // Copy tls image to a newly allocated area per thread
                MemoryBlock threadTls = Allocator.AllocateTlsMemory((uint)(_tlsData.Length + 0x30));
                CopyBufferToVirtualMemory(_tlsData, threadTls.VirtualAddress + 0x30);

                return threadTls;
            }
        }

        // Returns a native address for the given virtual address
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private void* GetNativeAddress(uint virtualAddress)
        {
            // For debugging purposes, access validation can happen here
            return (byte*)Allocator.GuestMemoryBase + virtualAddress;
        }

        public void Dispose()
        {
            Allocator.Dispose();
        }
    }
}