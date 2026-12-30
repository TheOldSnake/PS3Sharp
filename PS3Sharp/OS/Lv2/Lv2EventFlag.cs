using PS3Sharp.Cell.Ppu;
using PS3Sharp.GuestMemory;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Lv2
{
    internal sealed class Lv2EventFlag
    {
        internal enum SysEventFlagMode : uint
        {
            SysEventFlagWaitAnd = 0x01,
            SysEventFlagWaitOr = 0x02,
            SysEventFlagWaitClear = 0x10,
            SysEventFlagWaitClearAll = 0x20
        }

        private readonly MemoryManager _memoryManager;
        private readonly object _lock = new();
        private ulong _value;

        internal uint Handle { get; }

        // Can we implement this class without Monitor?

        internal Lv2EventFlag(ulong initialValue, MemoryManager memoryManager)
        {
            _value = initialValue;
            _memoryManager = memoryManager;
            Handle = _memoryManager.GetHandle();
        }

        internal void Set(ulong value)
        {
            lock (_lock)
            {
                _value |= value;
                Monitor.PulseAll(_lock);
            }
        }

        internal void Clear(ulong value)
        {
            lock (_lock)
            {
                _value &= value;
                Monitor.PulseAll(_lock);
            }
        }

        internal ulong Wait(PpuThread ppu, SysEventFlagMode mode, ulong pattern, ulong usTimeout, out ulong result)
        {
            lock (_lock)
            {
                bool isUsingTimeOut = usTimeout > 0;
                DateTime deadline = DateTime.UtcNow + TimeSpan.FromMicroseconds(usTimeout);

                while (!IsSatisfied(mode, pattern))
                {
                    // Monitor.Wait() releases the lock and waits until the thread is notified by Monitor.Pulse

                    if (isUsingTimeOut)
                    {
                        TimeSpan remainingTime = deadline - DateTime.UtcNow;

                        if (remainingTime <= TimeSpan.Zero)
                        {
                            // timeout
                            result = 0;
                            return CellETimedout;
                        }

                        if (!Monitor.Wait(_lock, remainingTime))
                        {
                            // timeout
                            result = 0;
                            return CellETimedout;
                        }
                    }
                    else
                    {
                        bool ok = InterruptableWait(ppu);

                        if (!ok)
                        {
                            result = 0;
                            return CellOk;
                        }
                    }
                }

                result = _value;   // This is not the error code
                Clear(mode, pattern);
                Monitor.PulseAll(_lock);

                return CellOk;
            }
        }

        internal ulong TryWait(SysEventFlagMode mode, ulong pattern, out ulong result)
        {
            result = 0;

            if (Monitor.TryEnter(_lock))
            {
                if (IsSatisfied(mode, pattern))
                {
                    result = _value;
                }

                Monitor.Exit(_lock);
                return CellOk;
            }
            else
            {
                return CellEBusy;
            }
        }

        private bool InterruptableWait(PpuThread ppu)
        {
            // Return true if the lock is acquired, false if the thread was interrupted
            while (true)
            {
                // Wait for 100ms
                if (Monitor.Wait(_lock, TimeSpan.FromMilliseconds(100)))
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

        private bool IsSatisfied(SysEventFlagMode mode, ulong pattern)
        {
            bool isAnd = (mode & SysEventFlagMode.SysEventFlagWaitAnd) != 0;
            bool isOr = (mode & SysEventFlagMode.SysEventFlagWaitOr) != 0;

            if (isAnd == isOr)
            {
                throw new InvalidOperationException("Invalid event flag wait mode");
            }

            if (isAnd)
            {
                // On all flags
                return (_value & pattern) == pattern;
            }
            else
            {
                // On any flag
                return (_value & pattern) != 0;
            }
        }

        private void Clear(SysEventFlagMode mode, ulong pattern)
        {
            bool clearPattern = (mode & SysEventFlagMode.SysEventFlagWaitClear) != 0;
            bool clearAll = (mode & SysEventFlagMode.SysEventFlagWaitClearAll) != 0;

            if (clearPattern)
            {
                // Clear only pattern flags
                _value &= ~pattern;
            }
            else if (clearAll)
            {
                // Clear all
                _value = 0;
            }
        }
    }
}
