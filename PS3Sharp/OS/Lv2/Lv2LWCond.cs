using PS3Sharp.Cell;
using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Modules;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Lv2
{
    // This implementation is under the assumption that this is very similar to LV2Cond,
    // But it uses LWMutex instead of Mutex
    internal sealed class Lv2LWCond
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct LWCondAttribute : IPS3Struct
        {
            internal InlineArray8<byte> Name;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct LWCond : IPS3Struct
        {
            internal BigEndianGuestPtr<Lv2LWMutex.LWMutex> LWMutex;
            internal BigEndian<uint> Id;
        }

        private readonly MemoryManager _memoryManager;
        private readonly SysLWMutex _sysLwMutex;
        private readonly ConcurrentDictionary<uint, Lv2CondWaiter> _threadCondWaiters = [];
        private readonly List<Lv2CondWaiter> _waiters = [];
        private readonly GuestPtr<LWCond> _instancePtr;
        private readonly GuestPtr<Lv2LWMutex.LWMutex> _mutexPtr;
        private readonly LWCondAttribute _attribute;

        internal uint Handle { get; }

        internal Lv2LWCond(GuestPtr<LWCond> condPtr, GuestPtr<Lv2LWMutex.LWMutex> mutexPtr, LWCondAttribute attribute, SysLWMutex sysLwMutexHandler, MemoryManager memoryManager)
        {
            _instancePtr = condPtr;
            _mutexPtr = mutexPtr;
            _sysLwMutex = sysLwMutexHandler;
            _attribute = attribute;
            _memoryManager = memoryManager;

            Handle = _memoryManager.GetHandle();
        }

        internal bool TryGetLWMutex([NotNullWhen(true)] out Lv2LWMutex? lv2lwmutex)
        {
            LWCond cond = _memoryManager.Read<LWCond>(_instancePtr);
            GuestPtr<Lv2LWMutex.LWMutex> lwmutexPtr = cond.LWMutex;
            Lv2LWMutex.LWMutex lwmutex = _memoryManager.Read<Lv2LWMutex.LWMutex>(lwmutexPtr);
            uint id = lwmutex.SleepQueue;

            return _sysLwMutex.GetLWMutex(id, out lv2lwmutex);
        }

        internal ulong Wait(PpuThread ppu, ulong us_timeout = 0)
        {
            if (!TryGetLWMutex(out Lv2LWMutex? lv2lwmutex))
            {
                return CellESrch;
            }

            if (!lv2lwmutex.IsEntered())
            {
                return 0xFFFFFFFFFFFFFFFF; // -1
            }

            // Add the thread to the wait list
            Lv2CondWaiter waiter = GetThreadCondWaiter(ppu.ThreadID);

            lock (_waiters)
            {
                _waiters.Add(waiter);
            }

            // Unlock the mutex
            lv2lwmutex.Unlock();

            bool ok;
            try
            {
                // Wait for a signal
                if (us_timeout > 0)
                {
                    ok = waiter.Event.Wait(TimeSpan.FromMicroseconds(us_timeout));
                }
                else
                {
                    ok = InterruptableWait(ppu, waiter);
                }
            }
            finally
            {

                // Reset the event
                waiter.Event.Reset();

                // Re aquire the lock
                lv2lwmutex.Lock(ppu, 0);

                // Remove the waiter from the list
                lock (_waiters)
                {
                    _waiters.Remove(waiter);
                }
            }

            return ok ? CellOk : CellETimedout;
        }

        internal ulong Signal()
        {
            lock (_waiters)
            {
                Lv2CondWaiter? waiter = _waiters.FirstOrDefault();
                waiter?.Event.Set();
            }

            return CellOk;
        }

        internal ulong SignalAll()
        {
            lock (_waiters)
            {
                foreach (Lv2CondWaiter? waiter in _waiters)
                {
                    waiter.Event.Set();
                }
            }

            return CellOk;
        }

        private static bool InterruptableWait(PpuThread ppu, Lv2CondWaiter waiter)
        {
            // Return true if the event is set, false if the thread was interrupted
            while (true)
            {
                // Wait for 100ms
                bool ok = waiter.Event.Wait(TimeSpan.FromMilliseconds(100));

                if (ok)
                {
                    return true;
                }

                // Check if the thread is interrupted by shutdown signal and must return immediately
                if (ppu.ShouldExit)
                {
                    return false;
                }
            }
        }

        private Lv2CondWaiter GetThreadCondWaiter(uint threadID)
        {
            // Look up the condWaiter instance in the dictionary
            if (_threadCondWaiters.TryGetValue(threadID, out Lv2CondWaiter? waiter))
            {
                return waiter;
            }

            // If it does not exist create one and add it
            Lv2CondWaiter condWaiter = new(threadID);
            bool success = _threadCondWaiters.TryAdd(threadID, condWaiter);

            if (!success)
            {
                throw new Exception($"[LV2LwCond] Could not add a CondWaiter instance to the dictionary");
            }

            return condWaiter;
        }
    }
}
