using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Lv2;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;
using static PS3Sharp.OS.Lv2.Lv2EventFlag;

namespace PS3Sharp.OS.Syscall
{
    internal sealed class SysEventFlag
    {
        private readonly MemoryManager _memoryManager;
        private readonly ConcurrentDictionary<uint, Lv2EventFlag> _eventFlags = new();

        internal SysEventFlag(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
        }

        internal ulong SysEventFlagCreate(PpuThread ppu)
        {
            GuestPtr<BigEndian<uint>> idPtr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg0);
            GuestVoidPtr attributesPtr = ppu.ReadArg<GuestVoidPtr>(Arg1);
            ulong initialValue = ppu.ReadArg<ulong>(Arg2);

            Lv2EventFlag eventFlag = new(initialValue, _memoryManager);
            AddEventFlag(eventFlag.Handle, eventFlag);

            _memoryManager.Write<BigEndian<uint>>(idPtr, eventFlag.Handle);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_create id = 0x{eventFlag.Handle:X8}");
            return CellOk;
        }

        internal ulong SysEventFlagDestroy(PpuThread ppu)
        {
            uint id = ppu.ReadArg<uint>(Arg0);
            RemoveEventFlag(id);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_destroy id = 0x{id:X8}");
            return CellOk;
        }

        internal ulong SysEventFlagWait(PpuThread ppu)
        {
            uint id = ppu.ReadArg<uint>(Arg0);
            ulong bitPattern = ppu.ReadArg<ulong>(Arg1);
            uint mode = ppu.ReadArg<uint>(Arg2);
            GuestPtr<BigEndian<ulong>> resultPtr = ppu.ReadArg<GuestPtr<BigEndian<ulong>>>(Arg3);
            ulong usTimeout = ppu.ReadArg<ulong>(Arg4);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_wait id = 0x{id:X8} mode = 0x{mode:X8} bp = 0x{bitPattern:X8}");

            if (!TryGetEventFlag(id, out Lv2EventFlag? eventFlag))
            {
                return CellESrch;
            }

            ulong errorCode = eventFlag.Wait(ppu, (SysEventFlagMode)mode, bitPattern, usTimeout, out ulong result);

            // is getting null supposed to happen?
            if (errorCode == CellOk && !resultPtr.IsNullPtr)
            {
                _memoryManager.Write<BigEndian<ulong>>(resultPtr, result);
            }

            return errorCode;
        }

        internal ulong SysEventFlagTryWait(PpuThread ppu)
        {
            uint id = ppu.ReadArg<uint>(Arg0);
            ulong bitPattern = ppu.ReadArg<ulong>(Arg1);
            uint mode = ppu.ReadArg<uint>(Arg2);
            GuestPtr<BigEndian<ulong>> resultPtr = ppu.ReadArg<GuestPtr<BigEndian<ulong>>>(Arg3);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_trywait id = 0x{id:X8} mode = 0x{mode:X8} bp = 0x{bitPattern:X8}");

            if (!TryGetEventFlag(id, out Lv2EventFlag? eventFlag))
            {
                return CellESrch;
            }

            ulong errorCode = eventFlag.TryWait((SysEventFlagMode)mode, bitPattern, out ulong result);

            // is getting null supposed to happen?
            if (errorCode == CellOk && !resultPtr.IsNullPtr)
            {
                _memoryManager.Write<BigEndian<ulong>>(resultPtr, result);
            }

            return errorCode;
        }

        internal ulong SysEventFlagSet(PpuThread ppu)
        {
            uint id = ppu.ReadArg<uint>(Arg0);
            ulong bitPattern = ppu.ReadArg<ulong>(Arg1);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_set id = 0x{id:X} bp = 0x{bitPattern:X8}");

            if (!TryGetEventFlag(id, out Lv2EventFlag? eventFlag))
            {
                return CellESrch;
            }

            eventFlag.Set(bitPattern);

            return CellOk;
        }

        internal ulong SysEventFlagClear(PpuThread ppu)
        {
            uint id = ppu.ReadArg<uint>(Arg0);
            ulong bitPattern = ppu.ReadArg<ulong>(Arg1);

            //Console.WriteLine($"[{ppu.ThreadName}] sys_event_flag_clear id = 0x{id:X} bp = 0x{bitPattern:X8}");

            if (!TryGetEventFlag(id, out Lv2EventFlag? eventFlag))
            {
                return CellESrch;
            }

            eventFlag.Clear(bitPattern);

            return CellOk;
        }

        internal bool TryGetEventFlag(uint handle, [NotNullWhen(true)] out Lv2EventFlag? eventFlag) => _eventFlags.TryGetValue(handle, out eventFlag);

        private void AddEventFlag(uint handle, Lv2EventFlag eventFlag)
        {
            if (!_eventFlags.TryAdd(handle, eventFlag))
            {
                throw new Exception($"[SysEventFlag] Could not add event flag: 0x{handle:X8} to dictionary");
            }
        }

        private void RemoveEventFlag(uint handle)
        {
            if (!_eventFlags.TryRemove(handle, out _))
            {
                throw new Exception($"[SysEventFlag] Could not remove event flag: 0x{handle:X8} from dictionary");
            }
        }
    }
}
