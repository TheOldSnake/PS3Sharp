using PS3Sharp.OS.Modules;

namespace PS3Sharp.OS
{
    internal sealed partial class Lv2SyscallDispatcher
    {
        public enum SyscallId : uint
        {
            SysProcessGetPId = 0x001,
            SysProcessExit = 0x003,
            SysProcessExit2 = 0x016,
            SysProcessIsSPULockLineReservationAddress = 0x00E,

            SysProcessGetSDKVersion = 0x019,

            SysPPUThreadYield = 0x02B,
            SysPPUThreadJoin = 0x02C,
            SysPPUThreadSetPriority = 0x02F,
            SysPPUThreadGetPriority = 0x030,
            SysPPUThreadGetStackInfo = 0x031,

            // sys_event_flag
            SysEventFlagCreate = 0x052,
            SysEventFlagDestroy = 0x053,
            SysEventFlagWait = 0x055,
            SysEventFlagTryWait = 0x056,
            SysEventFlagSet = 0x057,
            SysEventFlagClear = 0x076,

            // sys_semaphore
            SysSemaphoreCreate = 0x05A,
            SysSemaphoreDestroy = 0x05B,
            SysSemaphoreWait = 0x05C,
            SysSemaphoreTryWait = 0x05D,
            SysSemaphorePost = 0x05E,
            SysSemaphoreGetValue = 0x072,

            // sys_lwmutex
            SysLWMutexCreate = 0x05F,
            SysLWMutexDestroy = 0x060,
            SysLWMutexLock = 0x061,
            SysLWMutexTryLock = 0x062,
            SysLWMutexUnlock = 0x063,

            // sys_mutex
            SysMutexCreate = 0x064,
            SysMutexDestroy = 0x065,
            SysMutexLock = 0x066,
            SysMutexTryLock = 0x067,
            SysMutexUnlock = 0x068,

            // sys_cond
            SysCondCreate = 0x069,
            SysCondDestroy = 0x06A,
            SysCondWait = 0x06B,
            SysCondSignal = 0x06C,
            SysCondSignalAll = 0x06D,
            SysCondSignalTo = 0x06E,

            // sys_lwcond
            SysLWCondCreate = 0x06F,
            SysLWCondDestroy = 0x070,
            SysLWCondQueuqWait = 0x071,

            // sys_rwlock
            SysRWLockCreate = 0x078,
            SysRWLockDestroy = 0x079,
            SysRWLockRLock = 0x07A,
            SysRWLockTryRLock = 0x07B,
            SysRWLockRUnlock = 0x07C,
            SysRWLockWLock = 0x07D,
            SysRWLockTryWLock = 0x07E,
            SysRWLockWUnlock = 0x07F,

            // sys_event
            SysEventQueueCreate = 0x080,
            SysEventQueueDestroy = 0x081,
            SysEventQueueReceive = 0x082,
            SysEventQueueTryReceive = 0x083,
            SysEventFlagCancel = 0x084,
            SysEventQueueDrain = 0x085,
            SysEventPortCreate = 0x086,
            SysEventPortDestroy = 0x087,
            SysEventPortConnectLocal = 0x088,
            SysEventPortDisconnect = 0x089,
            SysEventPortSend = 0x08A,
            SysEventFlagGet = 0x08B,
            SysEventPortConnectIPC = 0x08C,

            // sys_timer
            SysTimerUSleep = 0x08D,
            SysTimerSleep = 0x08E,

            // sys_time
            SysTimeSetTimeZone = 0x08F,
            SysTimeGetTimeZone = 0x090,
            SysTimeGetCurrentTime = 0x091,
            SysTimeGetTimebaseFrequency = 0x093,

            // sys_spu
            SysSpuImageOpen = 0x09C,
            SysRawSpuCreate = 0x0A0,
            SysSpuInitialize = 0x0A9,
            SysSpuThreadGroupCreate = 0x0AA,
            SysSpuThreadInitialize = 0x0AC,
            SysSpuThreadGroupStart = 0x0AD,
            SysSpuThreadGroupJoin = 0x0B2,
            SysSpuThreadReadLS = 0x0B6,
            SysSpuThreadGroupConnectEvent = 0x0B9,
            SysSpuThreadWriteSpuMb = 0x0BE,
            SysSpuThreadConnectEvent = 0x0BF,
            SysSpuThreadGroupConnectEventAllThreads = 0x0FB,

            // sys_vm
            SysVmMemoryMap = 0x12C,

            // memory / mapper
            SysMMapperFreeSharedMemory = 0x149,
            SysMMapperAllocateAddress = 0x14A,
            SysMMapperFreeAddress = 0x14B,
            SysMMapperAllocateSharedMemory = 0x14C,
            SysMMapperMapSharedMemory = 0x14E,
            SysMMapperUnmapSharedMemory = 0x14F,
            SysMMapperSearchAndMap = 0x151,
            SysMemoryAllocate = 0x15C,
            SysMemoryFree = 0x15D,
            SysMemoryGetPageAttribute = 0x15F,
            SysMemoryGetUserMemorySize = 0x160,

            // tty
            SysTTYWrite = 0x193,

            // sys_prx
            SysPRXLoadModule = 0x1E0,
            SysPRXGetModuleIdByName = 0x1F0,

            // sys_storage
            SysStorageOpen = 0x258,
            SysStorageClose = 0x259,
            SysStorageRead = 0x25A,
            SysStorageGetDeviceInfo = 0x261,

            // sys_fs
            SysFsOpen = 0x321,
            SysFsRead = 0x322,
            SysFsWrite = 0x323,
            SysFsClose = 0x324,
            SysFsOpenDir = 0x325,
            SysFsReadDir = 0x326,
            SysFsCloseDir = 0x327,
            SysFsstat = 0x328,
            SysFsFstat = 0x329,
            SysFsLSeek = 0x332,

            // debug
            SysDbgPpuExceptionHandler = 0x3DC,
            CellGCMCallback = CellGcmSys.RsxCallbackSysId,
            ModuleCall = ModulePatcher.ModuleCallSysId
        }
    }
}
