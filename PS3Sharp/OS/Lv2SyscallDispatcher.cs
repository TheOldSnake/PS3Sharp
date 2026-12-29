using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.FileSystem;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Modules;
using PS3Sharp.OS.Syscall;
using System.Collections.Immutable;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS
{
    internal sealed partial class Lv2SyscallDispatcher : IDisposable
    {
        private const int SyscallIdReg = 11;      // R11 contains syscall number

        private readonly ThreadManager _threadManager;
        private readonly MemoryManager _memoryManager;
        private readonly ModulePatcher _modulePatcher;
        private readonly Prx.PrxManager _prxManager;
        private readonly ImmutableDictionary<SyscallId, Func<PpuThread, ulong>> _syscallTable;
        private readonly ImmutableDictionary<uint, Func<PpuThread, ulong>> _moduleTable;

        // Syscall handlers
        internal SysTty SysTTYHandler { get; }
        internal SysEvent SysEventHandler { get; }
        internal SysEventFlag SysEventFlagHandler { get; }
        internal SysFs SysFsHandler { get; }
        internal SysMemory SysMemoryHandler { get; }
        internal SysMMapper SysMMapperHandler { get; }
        internal SysMutex SysMutexHandler { get; }
        internal SysCond SysCondHandler { get; }
        internal SysPpuThread SysPPUThreadHandler { get; }
        internal SysProcess SysProcessHandler { get; }
        internal SysPrx SysPRXHandler { get; }
        internal SysRWLock SysRWLockHandler { get; }
        internal SysSemaphore SysSemaphoreHandler { get; }
        internal SysSpu SysSPUHandler { get; }   // TODO
        internal SysStorage SysStorageHandler { get; }
        internal SysTime SysTimeHandler { get; }
        internal SysTimer SysTimerHandler { get; }
        internal SysVm SysVmHandler { get; }
        internal SysUtil SysUtilHandler { get; }

        // Module handlers
        internal SysPrxForUser SysPrxForUserHandler { get; }
        internal SysLWMutex SysLwMutexHandler { get; }
        internal SysLwCond SysLwCondHandler { get; }
        internal CellGcmSys CellGcmSysHandler { get; }
        internal CellAudio CellAudioHandler { get; }
        internal CellVideoOut CellVideoOutHandler { get; }
        internal CellSysModule CellSysModuleHandler { get; }
        internal CellPngDec CellPngDecHandler { get; }
        internal CellResc CellRescHandler { get; }
        internal CellGame CellGameHandler { get; }
        internal CellRtc CellRtcHandler { get; }
        internal CellFs CellFsHandler { get; }
        internal SCENPTrophy SceNPTrophyHandler { get; }
        internal CellPad CellPadHandler { get; }
        internal SCENP SceNPHandler { get; }
        internal CellNetCtl CellNetCtlHandler { get; }
        internal CellSsl CellSslHandler { get; }
        internal CellIO CellIOHandler { get; }
        internal CellSysCache CellSysCache { get; }

        internal Lv2SyscallDispatcher(
            Prx.PrxManager prxManager,
            ModulePatcher modulePatcher,
            ThreadManager threadManager, 
            MemoryManager memoryManager,      
            FileSystemManager fileSystemManager, 
            CellGcmSys cellGcmSys, 
            CellPad cellPad, 
            CellGame cellGame)
        {
            _threadManager = threadManager;
            _memoryManager = memoryManager;
            _modulePatcher = modulePatcher;
            _prxManager = prxManager;

            // Initialize all syscall handlers
            SysTTYHandler = new(_memoryManager);
            SysEventHandler = new(_memoryManager);
            SysEventFlagHandler = new(_memoryManager);
            SysFsHandler = new(_memoryManager, fileSystemManager);
            SysMemoryHandler = new(_memoryManager);
            SysMMapperHandler = new(_memoryManager);
            SysMutexHandler = new(_memoryManager);
            SysProcessHandler = new(_memoryManager);
            SysPRXHandler = new(_memoryManager);
            SysRWLockHandler = new(_memoryManager);
            SysSemaphoreHandler = new(_memoryManager);
            SysStorageHandler = new(_memoryManager);
            SysTimeHandler = new(_memoryManager);
            SysTimerHandler = new(_memoryManager);

            SysVmHandler = new(_memoryManager);
            SysUtilHandler = new(_memoryManager);
            SysPPUThreadHandler = new(_threadManager, _memoryManager);
            SysSPUHandler = new(_threadManager, _memoryManager, fileSystemManager, SysEventHandler, SysEventFlagHandler);
            SysCondHandler = new(_memoryManager, SysMutexHandler);

            // Initialize all module handlers
            CellGcmSysHandler = cellGcmSys;
            CellPadHandler = cellPad;
            CellGameHandler = cellGame;
            SysPrxForUserHandler = new(_threadManager, _memoryManager);
            SysLwMutexHandler = new(_memoryManager);
            SysLwCondHandler = new(_memoryManager, SysLwMutexHandler);
            CellAudioHandler = new(_memoryManager, SysEventHandler);
            CellVideoOutHandler = new(_memoryManager);
            CellSysModuleHandler = new(_memoryManager);
            CellPngDecHandler = new(_memoryManager, fileSystemManager);
            CellRescHandler = new(_memoryManager, CellGcmSysHandler);
            CellRtcHandler = new(_memoryManager);
            CellFsHandler = new(_memoryManager, SysFsHandler);
            SceNPTrophyHandler = new(_memoryManager);
            SceNPHandler = new(_memoryManager);
            CellNetCtlHandler = new(_memoryManager);
            CellSslHandler = new(_memoryManager);
            CellIOHandler = new(_memoryManager);
            CellSysCache = new(_memoryManager, fileSystemManager);

            // Create dispatch tables
            _syscallTable = CreateSyscallTable();
            _moduleTable = CreateModuleTable();
        }

        internal void DispatchSyscall(PpuThread ppu, uint lev)
        {
            // Module calls have special lev
            if ((lev & ModulePatcher.ModuleCallLevMask) == ModulePatcher.ModuleCallLev)
            {
                DispatchModule(ppu, lev);
                return;
            }

            SyscallId id = (SyscallId)ppu.ReadArg<uint>(SyscallIdReg);

            // Gcm callback
            if (id == SyscallId.CellGCMCallback)
            {
                ulong result = CellGcmSysHandler.CellGcmCallback(ppu);
                ppu.SetReturnRegister(result);
                return;
            }

            // Actual syscall
            if (_syscallTable.TryGetValue(id, out Func<PpuThread, ulong>? handler))
            {
                ulong result = handler(ppu);
                ppu.SetReturnRegister(result);
            }
            else
            {
                Console.WriteLine($"Unknown syscall: 0x{(uint)id:X3}");
                ppu.SetReturnRegister(0);
            }
        }

        private void DispatchModule(PpuThread ppu, uint lev)
        {
            uint pc = ppu.GetPC();
            uint stubId = pc - 4;
            ModuleStubInfo info = _modulePatcher.GetModuleInfo(stubId);

            // Check if the call is linking (bctrl)
            if (info.IsLinking)
            {
                ppu.SetLR(pc);
            }

            // Check if function is imported and can be LLEd
            if (_prxManager.TryGetFunction(info.NId, out uint ptr))
            {
                // Directly jump to the module
                // Returning is handled by the code module code
                JumpModule(ppu, info, ptr);
                return;
            }

            // Fallback to HLE
            ulong result = HandleModule(ppu, info);
            ppu.SetReturnRegister(result);
        }

        private void JumpModule(PpuThread ppu, ModuleStubInfo info, uint ptr)
        {
            // Jump into the LLEd module
            uint pc = _memoryManager.Read<BigEndian<uint>>(ptr);
            uint toc = _memoryManager.Read<BigEndian<uint>>(ptr + 4);

            ppu.WriteReg<ulong>(0, pc);
            ppu.SetCtr(pc);
            ppu.SetPC(pc);
            ppu.SetToc(toc);

            //LogLLECall(ppu, info, pc);
        }

        private ulong HandleModule(PpuThread ppu, ModuleStubInfo info)
        {
            // Call the HLE handler if one exists
            if (_moduleTable.TryGetValue(info.NId, out Func<PpuThread, ulong>? handler))
            {
                return handler(ppu);
            }
            else
            {
                return ModuleStub(info, ppu);
            }
        }
        
        private ulong ModuleStub(ModuleStubInfo info, PpuThread ppu)
        {
            Console.WriteLine($"[{ppu.ThreadName}] unimplemented {info.ModuleName} -> {info.FunctionName}");
            return CellOk;
        }

        private void LogLLECall(PpuThread ppu, ModuleStubInfo info, uint pc)
        {
            uint arg0 = ppu.ReadArg<uint>(Arg0);
            uint arg1 = ppu.ReadArg<uint>(Arg1);
            uint arg2 = ppu.ReadArg<uint>(Arg2);
            uint lr = ppu.GetLR();
            Console.WriteLine($"[{ppu.ThreadName}] LLE Module Call: {info.FunctionName} arg0 = 0x{arg0:X8} arg1 = 0x{arg1:X8} arg2 = 0x{arg2:X8} lr = 0x{lr:X8} pc: 0x{pc:X8}");
        }

        public void Dispose()
        {
            CellPngDecHandler.Dispose();
        }
    }
}