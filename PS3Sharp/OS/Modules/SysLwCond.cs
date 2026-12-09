using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Lv2;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Modules
{
    internal sealed class SysLwCond
    { 
        // HLE implementation for the module 
        // TODO: Implement the syscalls

        private readonly MemoryManager _memoryManager;
        private readonly SysLWMutex _sysLwMutex;
        private readonly ConcurrentDictionary<uint, Lv2LWCond> _conds = [];

        internal SysLwCond(MemoryManager memoryManager, SysLWMutex lwMutexHandler)
        {
            _memoryManager = memoryManager;
            _sysLwMutex = lwMutexHandler;
        }

        internal ulong SysLwCondCreate(PpuThread ppu)
        {
            GuestPtr<Lv2LWCond.LWCond> lwcondPtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCond>>(Arg0);
            GuestPtr<Lv2LWMutex.LWMutex> lwmutexPtr = ppu.ReadArg<GuestPtr<Lv2LWMutex.LWMutex>>(Arg1);
            GuestPtr<Lv2LWCond.LWCondAttribute> attributePtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCondAttribute>>(Arg2);

            Lv2LWCond.LWCondAttribute attribute = _memoryManager.Read<Lv2LWCond.LWCondAttribute>(attributePtr);
            Lv2LWCond lv2lwcond = new(lwcondPtr, lwmutexPtr, attribute, _sysLwMutex, _memoryManager);

            // Lv2 struct for the lwcond
            Lv2LWCond.LWCond lwcond = new()
            {
                LWMutex = lwmutexPtr,
                Id = lv2lwcond.Handle
            };

            AddLwCond(lv2lwcond);
            _memoryManager.Write(lwcondPtr, lwcond);

            return CellOk;
        }

        internal ulong SysLwCondWait(PpuThread ppu)
        {
            GuestPtr<Lv2LWCond.LWCond> lwcondPtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCond>>(Arg0);
            ulong timeout = ppu.ReadArg<ulong>(Arg1);

            Lv2LWCond.LWCond lwcond = _memoryManager.Read<Lv2LWCond.LWCond>(lwcondPtr);
            uint id = lwcond.Id;

            if (TryGetLwCond(id, out Lv2LWCond? cond))
            {
                return cond.Wait(ppu, timeout);
            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLwCondSignal(PpuThread ppu)
        {
            GuestPtr<Lv2LWCond.LWCond> lwcondPtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCond>>(Arg0);

            Lv2LWCond.LWCond lwcond = _memoryManager.Read<Lv2LWCond.LWCond>(lwcondPtr);
            uint id = lwcond.Id;

            if (TryGetLwCond(id, out Lv2LWCond? cond))
            {
                return cond.Signal();
            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLwCondSignalAll(PpuThread ppu)
        {
            GuestPtr<Lv2LWCond.LWCond> lwcondPtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCond>>(Arg0);

            Lv2LWCond.LWCond lwcond = _memoryManager.Read<Lv2LWCond.LWCond>(lwcondPtr);
            uint id = lwcond.Id;

            if (TryGetLwCond(id, out Lv2LWCond? cond))
            {
                return cond.SignalAll();
            }
            else
            {
                return CellESrch;
            }
        }

        internal ulong SysLwCondDestroy(PpuThread ppu)
        {
            GuestPtr<Lv2LWCond.LWCond> lwcondPtr = ppu.ReadArg<GuestPtr<Lv2LWCond.LWCond>>(Arg0);

            Lv2LWCond.LWCond lwcond = _memoryManager.Read<Lv2LWCond.LWCond>(lwcondPtr);
            uint id = lwcond.Id;

            if (!TryGetLwCond(id, out Lv2LWCond? cond))
            {
                return CellESrch;
            }

            RemoveLwCond(id);
            _memoryManager.Write<Lv2LWCond.LWCond>(lwcondPtr, default);

            return CellOk;
        }

        internal bool TryGetLwCond(uint id, [NotNullWhen(true)] out Lv2LWCond? cond) => _conds.TryGetValue(id, out cond);

        private void AddLwCond(Lv2LWCond cond)
        {
            if (!_conds.TryAdd(cond.Handle, cond))
            {
                throw new Exception($"[SysLWCond] Could not add cond 0x{cond.Handle:X8} to dictionary");
            }
        }

        private void RemoveLwCond(uint cond_id)
        {
            if (!_conds.TryRemove(cond_id, out _))
            {
                throw new Exception($"[SysLWCond] Could not remove cond 0x{cond_id:X8} from dictionary");
            }
        }
    }
}
