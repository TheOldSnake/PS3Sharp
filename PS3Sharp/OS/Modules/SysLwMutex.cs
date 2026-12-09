using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Lv2;
using System.Collections.Concurrent;

using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;
using static PS3Sharp.OS.Lv2.Lv2LWMutex;

namespace PS3Sharp.OS.Modules
{

    // This is for sys_lwmutex module, not _sys_lwmutex (the syscalls)
    internal sealed class SysLWMutex
    {
        private readonly MemoryManager _memoryManager;
        private readonly ConcurrentDictionary<uint, Lv2LWMutex> _lwMutexes = [];

        internal SysLWMutex(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal ulong SysLWmutexCreate(PpuThread ppu)
        {
            GuestPtr<LWMutex> lwmutex_ptr = ppu.ReadArg<GuestPtr<LWMutex>>(Arg0);
            GuestPtr<LWMutexAttrib> attribute_ptr = ppu.ReadArg<GuestPtr<LWMutexAttrib>>(Arg1);

            if (lwmutex_ptr.IsNullPtr || attribute_ptr.IsNullPtr)
            {
                Console.WriteLine($"[SysLwMutex] sys_lwmutex_create: got nullptr -> CELL_EAGAIN");
                return CellEAgain;
            }

            uint id = _memoryManager.GetHandle();

            LWMutexAttrib attribute = _memoryManager.Read<LWMutexAttrib>(attribute_ptr);
            LWMutex lwmutex = _memoryManager.Read<LWMutex>(lwmutex_ptr);

            lwmutex.Owner = 0xFFFFFFFF; //-1 = free
            lwmutex.Waiter = 0;
            lwmutex.Attribute = attribute.Protocol | attribute.Recursive;
            lwmutex.RecursiveCount = 0;
            lwmutex.SleepQueue = id;    // Store the handle in the "SleepQueue" 

            _memoryManager.Write<LWMutex>(lwmutex_ptr, lwmutex);

            //Console.WriteLine($"[SysLwMutex] sys_lwmutex_create id: 0x{id:X8}");

            Lv2LWMutex mutex = new(lwmutex_ptr, attribute, _memoryManager);
            AddLWMutex(id, mutex);

            return CellOk;
        }

        internal ulong SysLWmutexLock(PpuThread ppu)
        {
            GuestPtr<LWMutex> lwmutex_ptr = ppu.ReadArg<GuestPtr<LWMutex>>(Arg0);
            ulong us_timeout = ppu.ReadArg<ulong>(Arg1);

            LWMutex mutex = _memoryManager.Read<LWMutex>(lwmutex_ptr);
            uint id = mutex.SleepQueue;

            //Console.WriteLine($"[SysLwMutex] sys_lwmutex_lock id: 0x{id:X8}");

            if (GetLWMutex(id, out Lv2LWMutex? lwmutex))
            {
                return lwmutex.Lock(ppu, us_timeout);
            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLWmutexTryLock(PpuThread ppu)
        {
            GuestPtr<LWMutex> lwmutex_ptr = ppu.ReadArg<GuestPtr<LWMutex>>(Arg0);

            LWMutex mutex = _memoryManager.Read<LWMutex>(lwmutex_ptr);
            uint id = mutex.SleepQueue;

            //Console.WriteLine($"[SysLwMutex] sys_lwmutex_trylock id: 0x{id:X8}");

            if (GetLWMutex(id, out Lv2LWMutex? lwmutex))
            {
                return lwmutex.TryLock(ppu);

            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLWmutexUnlock(PpuThread ppu)
        {
            GuestPtr<LWMutex> lwmutex_ptr = ppu.ReadArg<GuestPtr<LWMutex>>(Arg0);

            LWMutex mutex = _memoryManager.Read<LWMutex>(lwmutex_ptr);
            uint id = mutex.SleepQueue;

            //Console.WriteLine($"[SysLwMutex] sys_lwmutex_unlock id: 0x{id:X8}");

            if (GetLWMutex(id, out Lv2LWMutex? lwmutex))
            {
                return lwmutex.Unlock();

            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLWmutexDestroy(PpuThread ppu)
        {
            GuestPtr<LWMutex> lwmutex_ptr = ppu.ReadArg<GuestPtr<LWMutex>>(Arg0);

            LWMutex mutex = _memoryManager.Read<LWMutex>(lwmutex_ptr);
            uint id = mutex.SleepQueue;

            //Console.WriteLine($"[SysLwMutex] sys_lwmutex_destroy id: 0x{id:X8}");
            RemoveLWMutex(id);

            return CellOk;
        }

        internal bool GetLWMutex(uint id, out Lv2LWMutex? mutex) => _lwMutexes.TryGetValue(id, out mutex);

        private void AddLWMutex(uint id, Lv2LWMutex mutex)
        {
            bool success = _lwMutexes.TryAdd(id, mutex);

            if (!success)
            {
                throw new Exception($"[SysLwMutex] Could not add lwmutex 0x{id:X8} to dictionary");
            }
        }

        private void RemoveLWMutex(uint id)
        {
            bool success = _lwMutexes.TryRemove(id, out _);

            if (!success)
            {
                throw new Exception($"[SysLwMutex] Could not remove lwmutex 0x{id:X8} from dictionary");
            }
        }
    }
}
