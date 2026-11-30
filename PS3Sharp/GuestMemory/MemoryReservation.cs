namespace PS3Sharp.GuestMemory
{
    internal sealed partial class MemoryManager
    {
        internal readonly struct MemoryReservation
        {
            internal readonly uint ThreadID { get; }
            internal readonly ulong AddressStart { get; }
            internal readonly ulong Size { get; }
            internal readonly ulong AddressEnd => AddressStart + Size;

            // Registered wake up event for SPU threads
            internal readonly ManualResetEventSlim? LostReservationEvent { get; }

            internal MemoryReservation(uint threadID, ulong addressStart, ulong size, ManualResetEventSlim? lostReservationEvent)
            {
                ThreadID = threadID;
                AddressStart = addressStart;
                Size = size;
                LostReservationEvent = lostReservationEvent;
            }

            internal bool Contains(ulong accessStart, ulong size)
            {
                ulong accessEnd = accessStart + size;
                return accessStart >= AddressStart && accessEnd <= AddressEnd;
            }

            internal bool OverlapsWith(ulong accessStart, ulong size)
            {
                ulong accessEnd = accessStart + size;
                return accessStart < AddressEnd && accessEnd > AddressStart;
            }

            // Notify the thread by setting the event, if it exists
            internal void SetEvent() => LostReservationEvent?.Set();
        }
    }
}