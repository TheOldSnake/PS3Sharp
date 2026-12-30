using PS3Sharp.Cell.Ppu;
using PS3Sharp.OS.NId;
using System.Collections.Immutable;

namespace PS3Sharp.OS
{
    internal sealed partial class Lv2SyscallDispatcher
    {
        private ImmutableDictionary<SyscallId, Func<PpuThread, ulong>> CreateSyscallTable()
        {
            // Create a syscall table
            ImmutableDictionary<SyscallId, Func<PpuThread, ulong>> syscallTable = new Dictionary<SyscallId, Func<PpuThread, ulong>>()
            {
                [SyscallId.SysTTYWrite] = SysTTYHandler.SysTTYWrite,

                [SyscallId.SysEventQueueCreate] = SysEventHandler.SysEventQueueCreate,
                [SyscallId.SysEventQueueDestroy] = SysEventHandler.SysEventQueueDestroy,
                [SyscallId.SysEventQueueDrain] = SysEventHandler.SysEventQueueDrain,
                [SyscallId.SysEventQueueReceive] = SysEventHandler.SysEventQueueReceive,
                [SyscallId.SysEventQueueTryReceive] = SysEventHandler.SysEventQueueTryReceive,

                [SyscallId.SysEventPortCreate] = SysEventHandler.SysEventPortCreate,
                [SyscallId.SysEventPortDestroy] = SysEventHandler.SysEventPortDestroy,
                [SyscallId.SysEventPortConnectIPC] = SysEventHandler.SysEventPortConnectIPC,
                [SyscallId.SysEventPortConnectLocal] = SysEventHandler.SysEventPortConnectLocal,
                [SyscallId.SysEventPortSend] = SysEventHandler.SysEventPortSend,
                [SyscallId.SysEventPortDisconnect] = SysEventHandler.SysEventPortDisconnect,

                [SyscallId.SysEventFlagCreate] = SysEventFlagHandler.SysEventFlagCreate,
                [SyscallId.SysEventFlagDestroy] = SysEventFlagHandler.SysEventFlagDestroy,
                [SyscallId.SysEventFlagSet] = SysEventFlagHandler.SysEventFlagSet,
                [SyscallId.SysEventFlagWait] = SysEventFlagHandler.SysEventFlagWait,
                [SyscallId.SysEventFlagTryWait] = SysEventFlagHandler.SysEventFlagTryWait,
                [SyscallId.SysEventFlagClear] = SysEventFlagHandler.SysEventFlagClear,

                [SyscallId.SysFsOpen] = SysFsHandler.SysFsOpen,
                [SyscallId.SysFsClose] = SysFsHandler.SysFsClose,

                [SyscallId.SysFsOpenDir] = SysFsHandler.SysFsOpenDir,
                [SyscallId.SysFsReadDir] = SysFsHandler.SysFsReadDir,
                [SyscallId.SysFsCloseDir] = SysFsHandler.SysFsCloseDir,

                [SyscallId.SysFsstat] = SysFsHandler.SysFsStat,
                [SyscallId.SysFsFstat] = SysFsHandler.SysFsFstat,
                [SyscallId.SysFsRead] = SysFsHandler.SysFsRead,
                [SyscallId.SysFsWrite] = SysFsHandler.SysFsWrite,
                [SyscallId.SysFsLSeek] = SysFsHandler.SysFsLseek,

                [SyscallId.SysMemoryAllocate] = SysMemoryHandler.SysMemoryAllocate,
                [SyscallId.SysMemoryFree] = SysMemoryHandler.SysMemoryFree,
                [SyscallId.SysMemoryGetPageAttribute] = SysMemoryHandler.SysMemoryGetPageAttribute,
                [SyscallId.SysMemoryGetUserMemorySize] = SysMemoryHandler.SysMemoryGetUserMemorySize,

                [SyscallId.SysMMapperFreeSharedMemory] = SysMMapperHandler.SysMMapperFreeSharedMemory,
                [SyscallId.SysMMapperAllocateAddress] = SysMMapperHandler.SysMMapperAllocateAddress,
                [SyscallId.SysMMapperFreeAddress] = SysMMapperHandler.SysMMapperFreeAddress,
                [SyscallId.SysMMapperAllocateSharedMemory] = SysMMapperHandler.SysMMapperAllocateSharedMemory,
                [SyscallId.SysMMapperMapSharedMemory] = SysMMapperHandler.SysMMapperMapSharedMemory,
                [SyscallId.SysMMapperUnmapSharedMemory] = SysMMapperHandler.SysMMapperUnmapSharedMemory,
                [SyscallId.SysMMapperSearchAndMap] = SysMMapperHandler.SysMMapperSearchAndMap,

                [SyscallId.SysMutexCreate] = SysMutexHandler.SysMutexCreate,
                [SyscallId.SysMutexDestroy] = SysMutexHandler.SysMutexDestroy,
                [SyscallId.SysMutexLock] = SysMutexHandler.SysMutexLock,
                [SyscallId.SysMutexTryLock] = SysMutexHandler.SysMutexTryLock,
                [SyscallId.SysMutexUnlock] = SysMutexHandler.SysMutexUnlock,

                [SyscallId.SysCondCreate] = SysCondHandler.SysCondCreate,
                [SyscallId.SysCondDestroy] = SysCondHandler.SysCondDestroy,
                [SyscallId.SysCondSignal] = SysCondHandler.SysCondSignal,
                [SyscallId.SysCondSignalAll] = SysCondHandler.SysCondSignalAll,
                [SyscallId.SysCondSignalTo] = SysCondHandler.SysCondSignalTo,
                [SyscallId.SysCondWait] = SysCondHandler.SysCondWait,

                [SyscallId.SysPPUThreadSetPriority] = SysPPUThreadHandler.SysPPUThreadSetPriority,
                [SyscallId.SysPPUThreadGetPriority] = SysPPUThreadHandler.SysPPUThreadGetPriority,
                [SyscallId.SysPPUThreadGetStackInfo] = SysPPUThreadHandler.SysPPUThreadGetStackInfo,
                [SyscallId.SysPPUThreadJoin] = SysPPUThreadHandler.SysPPUThreadJoin,
                [SyscallId.SysPPUThreadYield] = SysPPUThreadHandler.SysPPUThreadYield,

                [SyscallId.SysProcessExit] = SysProcessHandler.SysProcessExit,
                [SyscallId.SysProcessExit2] = SysProcessHandler.SysProcessExit2,
                [SyscallId.SysProcessGetPId] = SysProcessHandler.SysProcessGetPID,
                [SyscallId.SysProcessGetSDKVersion] = SysProcessHandler.SysProcessGetSDKVersion,
                [SyscallId.SysProcessIsSPULockLineReservationAddress] = SysProcessHandler.SysProcessIsSPULockLineReservationAddress,

                [SyscallId.SysPRXGetModuleIdByName] = SysPRXHandler.SysPRXGetModuleIDByName,
                [SyscallId.SysPRXLoadModule] = SysPRXHandler.SysPRXLoadModule,

                [SyscallId.SysRWLockCreate] = SysRWLockHandler.SysRWLockCreate,
                [SyscallId.SysRWLockDestroy] = SysRWLockHandler.SysRWLockDestroy,
                [SyscallId.SysRWLockRLock] = SysRWLockHandler.SysRWLockRLock,
                [SyscallId.SysRWLockRUnlock] = SysRWLockHandler.SysRWLockRUnlock,
                [SyscallId.SysRWLockWLock] = SysRWLockHandler.SysRWLockWLock,
                [SyscallId.SysRWLockWUnlock] = SysRWLockHandler.SysRWLockWUnlock,
                [SyscallId.SysRWLockTryRLock] = SysRWLockHandler.SysRWLockTryRLock,
                [SyscallId.SysRWLockTryWLock] = SysRWLockHandler.SysRWLockTryWLock,

                [SyscallId.SysSemaphoreCreate] = SysSemaphoreHandler.SysSemaphoreCreate,
                [SyscallId.SysSemaphoreDestroy] = SysSemaphoreHandler.SysSemaphoreDestroy,
                [SyscallId.SysSemaphoreWait] = SysSemaphoreHandler.SysSemaphoreWait,
                [SyscallId.SysSemaphoreTryWait] = SysSemaphoreHandler.SysSemaphoreTryWait,
                [SyscallId.SysSemaphorePost] = SysSemaphoreHandler.SysSemaphorePost,
                [SyscallId.SysSemaphoreGetValue] = SysSemaphoreHandler.SysSemaphoreGetValue,

                [SyscallId.SysStorageOpen] = SysStorageHandler.SysStorageOpen,
                [SyscallId.SysStorageClose] = SysStorageHandler.SysStorageClose,
                [SyscallId.SysStorageRead] = SysStorageHandler.SysStorageRead,
                [SyscallId.SysStorageGetDeviceInfo] = SysStorageHandler.SysStorageGetDeviceInfo,

                [SyscallId.SysTimeGetCurrentTime] = SysTimeHandler.SysTimeGetCurrentTime,
                [SyscallId.SysTimeGetTimeZone] = SysTimeHandler.SysTimeGetTimeZone,
                [SyscallId.SysTimeGetTimebaseFrequency] = SysTimeHandler.SysTimeGetTimebaseFrequency,

                [SyscallId.SysSpuImageOpen] = SysSPUHandler.SysSpuImageOpen,
                [SyscallId.SysRawSpuCreate] = SysSPUHandler.SysRawSpuCreate,
                [SyscallId.SysSpuInitialize] = SysSPUHandler.SysSpuInitialize,
                [SyscallId.SysSpuThreadGroupCreate] = SysSPUHandler.SysSpuThreadGroupCreate,
                [SyscallId.SysSpuThreadInitialize] = SysSPUHandler.SysSpuThreadInitialize,
                [SyscallId.SysSpuThreadGroupStart] = SysSPUHandler.SysSpuThreadGroupStart,
                [SyscallId.SysSpuThreadGroupJoin] = SysSPUHandler.SysSpuThreadGroupJoin,
                [SyscallId.SysSpuThreadReadLS] = SysSPUHandler.SysSpuThreadReadLS,
                [SyscallId.SysSpuThreadGroupConnectEvent] = SysSPUHandler.SysSpuThreadGroupConnectEvent,
                [SyscallId.SysSpuThreadWriteSpuMb] = SysSPUHandler.SysSpuThreadWriteSpuMb,
                [SyscallId.SysSpuThreadConnectEvent] = SysSPUHandler.SysSpuThreadConnectEvent,
                [SyscallId.SysSpuThreadGroupConnectEventAllThreads] = SysSPUHandler.SysSpuThreadGroupConnectEventAllThreads,

                [SyscallId.SysTimerSleep] = SysTimerHandler.SysTimerSleep,
                [SyscallId.SysTimerUSleep] = SysTimerHandler.SysTimerUSleep,

                [SyscallId.SysVmMemoryMap] = SysVmHandler.SysVmMemoryMap
            }.ToImmutableDictionary();

            return syscallTable;
        }

        private ImmutableDictionary<uint, Func<PpuThread, ulong>> CreateModuleTable()
        {
            // Create a module table (TODO: ID table or enum)
            ImmutableDictionary<uint, Func<PpuThread, ulong>> moduleTable = new Dictionary<uint, Func<PpuThread, ulong>>()
            {
                // SysPrxForUser
                [NIdManager.GetNID("sys_process_exit")] = SysPrxForUserHandler.SysProcessExit,
                [NIdManager.GetNID("sys_initialize_tls")] = SysPrxForUserHandler.SysInitializeTLS,
                [NIdManager.GetNID("sys_spinlock_initialize")] = SysPrxForUserHandler.SysSpinlockInitialize,
                [NIdManager.GetNID("sys_spinlock_lock")] = SysPrxForUserHandler.SysSpinlockLock,
                [NIdManager.GetNID("sys_spinlock_unlock")] = SysPrxForUserHandler.SysSpinlockUnlock,
                [NIdManager.GetNID("_sys_memset")] = SysPrxForUserHandler._Sys_Memset,
                [NIdManager.GetNID("_sys_strncpy")] = SysPrxForUserHandler._Sys_Strncpy,

                // SysLwMutex
                [NIdManager.GetNID("sys_lwmutex_create")] = SysLwMutexHandler.SysLWmutexCreate,
                [NIdManager.GetNID("sys_lwmutex_lock")] = SysLwMutexHandler.SysLWmutexLock,
                [NIdManager.GetNID("sys_lwmutex_trylock")] = SysLwMutexHandler.SysLWmutexTryLock,
                [NIdManager.GetNID("sys_lwmutex_unlock")] = SysLwMutexHandler.SysLWmutexUnlock,
                [NIdManager.GetNID("sys_lwmutex_destroy")] = SysLwMutexHandler.SysLWmutexDestroy,

                // SysLwCond
                [NIdManager.GetNID("sys_lwcond_create")] = SysLwCondHandler.SysLwCondCreate,
                [NIdManager.GetNID("sys_lwcond_wait")] = SysLwCondHandler.SysLwCondWait,
                [NIdManager.GetNID("sys_lwcond_signal")] = SysLwCondHandler.SysLwCondSignal,
                [NIdManager.GetNID("sys_lwcond_signal_all")] = SysLwCondHandler.SysLwCondSignalAll,
                [NIdManager.GetNID("sys_lwcond_destroy")] = SysLwCondHandler.SysLwCondDestroy,

                // SysPPUThread
                [NIdManager.GetNID("sys_ppu_thread_get_id")] = SysPPUThreadHandler.SysPPUThreadGetID,
                [NIdManager.GetNID("sys_ppu_thread_create")] = SysPPUThreadHandler.SysPPUThreadCreate,
                [NIdManager.GetNID("sys_ppu_thread_exit")] = SysPPUThreadHandler.SysPPUThreadExit,
                [NIdManager.GetNID("sys_ppu_thread_once")] = SysPPUThreadHandler.SysPPUThreadOnce,

                // Sys SPU
                [NIdManager.GetNID("sys_spu_image_import")] = SysSPUHandler.SysSpuImageImport,

                // SysTime
                [NIdManager.GetNID("sys_time_get_system_time")] = SysTimeHandler.SysTimeGetSystemTime,

                // SysPrxForUser 
                [NIdManager.GetNID("_sys_process_atexitspawn")] = SysPrxForUserHandler._Sys_Process_atexitspawn,
                [NIdManager.GetNID("_sys_process_at_Exitspawn")] = SysPrxForUserHandler._Sys_Process_at_Exitspawn,
                [NIdManager.GetNID("sys_game_process_exitspawn2")] = SysPrxForUserHandler.Sys_game_process_exitspawn2,
                [NIdManager.GetNID("sys_prx_exitspawn_with_level")] = SysPrxForUserHandler.Sys_Prx_Exitspawn_With_Level,

                // CellGcmSys
                [NIdManager.GetNID("_cellGcmInitBody")] = CellGcmSysHandler.CellGcmInitBody,
                [NIdManager.GetNID("cellGcmSetDefaultCommandBuffer")] = CellGcmSysHandler.CellGcmSetDefaultCommandBuffer,
                [NIdManager.GetNID("cellGcmGetConfiguration")] = CellGcmSysHandler.CellGcmGetConfiguration,
                [NIdManager.GetNID("cellGcmGetControlRegister")] = CellGcmSysHandler.CellGcmGetControlRegister,
                [NIdManager.GetNID("cellGcmAddressToOffset")] = CellGcmSysHandler.CellGcmAddressToOffset,
                [NIdManager.GetNID("cellGcmGetLabelAddress")] = CellGcmSysHandler.CellGcmGetLabelAddress,
                [NIdManager.GetNID("cellGcmSetFlipMode")] = CellGcmSysHandler.CellGcmSetFlipMode,
                [NIdManager.GetNID("cellGcmSetDisplayBuffer")] = CellGcmSysHandler.CellGcmSetDisplayBuffer,
                [NIdManager.GetNID("cellGcmResetFlipStatus")] = CellGcmSysHandler.CellGcmResetFlipStatus,

                [NIdManager.GetNID("cellGcmSetFlip")] = CellGcmSysHandler.CellGcmSetFlip,
                [NIdManager.GetNID("cellGcmSetPrepareFlip")] = CellGcmSysHandler.CellGcmSetPrepareFlip,
                [NIdManager.GetNID("_cellGcmSetFlipCommand")] = CellGcmSysHandler.CellGcmSetFlip,
                [NIdManager.GetNID("_cellGcmSetFlipCommandWithWaitLabel")] = CellGcmSysHandler.CellGcmSetFlipCommandWithWaitLabel,

                [NIdManager.GetNID("cellGcmSetWaitFlip")] = CellGcmSysHandler.CellGcmSetWaitFlip,
                [NIdManager.GetNID("cellGcmGetFlipStatus")] = CellGcmSysHandler.CellGcmGetFlipStatus,
                [NIdManager.GetNID("cellGcmGetTiledPitchSize")] = CellGcmSysHandler.CellGcmGetTiledPitchSize,
                [NIdManager.GetNID("cellGcmSetTileInfo")] = CellGcmSysHandler.CellGcmSetTileInfo,
                [NIdManager.GetNID("cellGcmBindTile")] = CellGcmSysHandler.CellGcmBindTile,
                [NIdManager.GetNID("cellGcmSetTile")] = CellGcmSysHandler.CellGcmSetTile,
                [NIdManager.GetNID("cellGcmBindZcull")] = CellGcmSysHandler.CellGcmBindZcull,
                [NIdManager.GetNID("cellGcmSetDebugOutputLevel")] = CellGcmSysHandler.CellGcmSetDebugOutputLevel,
                [NIdManager.GetNID("cellGcmMapMainMemory")] = CellGcmSysHandler.CellGcmMapMainMemory,
                [NIdManager.GetNID("cellGcmMapEaIoAddress")] = CellGcmSysHandler.CellGcmMapEAIOAddress,
                [NIdManager.GetNID("cellGcmMapEaIoAddressWithFlags")] = CellGcmSysHandler.CellGcmMapEaIoAddressWithFlags,
                [NIdManager.GetNID("cellGcmGetOffsetTable")] = CellGcmSysHandler.CellGcmGetOffsetTable,
                [NIdManager.GetNID("cellGcmGetReportDataAddressLocation")] = CellGcmSysHandler.CellGcmGetReportDataAddressLocation,
                [NIdManager.GetNID("cellGcmGetReportDataLocation")] = CellGcmSysHandler.CellGcmGetReportDataLocation,
                [NIdManager.GetNID("cellGcmSetVBlankFrequency")] = CellGcmSysHandler.CellGcmSetVBlankFrequency,
                [NIdManager.GetNID("cellGcmSetSecondVFrequency")] = CellGcmSysHandler.CellGcmSetSecondVFrequency,
                [NIdManager.GetNID("cellGcmSetVBlankHandler")] = CellGcmSysHandler.CellGcmSetVBlankHandler,
                [NIdManager.GetNID("cellGcmSetFlipHandler")] = CellGcmSysHandler.CellGcmSetFlipHandler,
                [NIdManager.GetNID("cellGcmGetLastFlipTime")] = CellGcmSysHandler.CellGcmGetLastFlipTime,
                [NIdManager.GetNID("cellGcmGetLastSecondVTime")] = CellGcmSysHandler.CellGcmGetLastSecondVTime,
                [NIdManager.GetNID("cellGcmGetDefaultCommandWordSize")] = CellGcmSysHandler.CellGcmGetDefaultCommandWordSize,
                [NIdManager.GetNID("cellGcmGetDefaultSegmentWordSize")] = CellGcmSysHandler.CellGcmGetDefaultSegmentWordSize,

                // CellAudio
                [NIdManager.GetNID("cellAudioInit")] = CellAudioHandler.CellAudioInit,
                [NIdManager.GetNID("cellAudioPortOpen")] = CellAudioHandler.CellAudioPortOpen,
                [NIdManager.GetNID("cellAudioGetPortConfig")] = CellAudioHandler.CellAudioGetPortConfig,
                [NIdManager.GetNID("cellAudioPortStart")] = CellAudioHandler.CellAudioPortStart,
                [NIdManager.GetNID("cellAudioPortStop")] = CellAudioHandler.CellAudioPortStop,
                [NIdManager.GetNID("cellAudioQuit")] = CellAudioHandler.CellAudioQuit,
                [NIdManager.GetNID("cellAudioCreateNotifyEventQueue")] = CellAudioHandler.CellAudioCreateNotifyEventQueue,
                [NIdManager.GetNID("cellAudioSetNotifyEventQueue")] = CellAudioHandler.CellAudioSetNotifyEventQueue,

                // CellVideoOut
                [NIdManager.GetNID("cellVideoOutGetResolutionAvailability")] = CellVideoOutHandler.CellVideoOutGetResolutionAvailability,
                [NIdManager.GetNID("cellVideoOutConfigure")] = CellVideoOutHandler.CellVideoOutConfigure,
                [NIdManager.GetNID("cellVideoOutGetResolution")] = CellVideoOutHandler.CellVideoOutGetResolution,
                [NIdManager.GetNID("cellVideoOutGetState")] = CellVideoOutHandler.CellVideoOutGetState,
                [NIdManager.GetNID("cellVideoOutGetNumberOfDevice")] = CellVideoOutHandler.CellVideoOutGetNumberOfDevice,
                [NIdManager.GetNID("cellVideoOutGetDeviceInfo")] = CellVideoOutHandler.CellVideoOutGetDeviceInfo,

                // SysUtil / AudioOut / SaveData / MsgDialog
                [NIdManager.GetNID("cellSysutilRegisterCallback")] = SysUtilHandler.CellSysutilRegisterCallback,
                [NIdManager.GetNID("cellSysutilUnregisterCallback")] = SysUtilHandler.CellSysutilUnregisterCallback,
                [NIdManager.GetNID("cellSysutilCheckCallback")] = SysUtilHandler.CellSysutilCheckCallback,

                [NIdManager.GetNID("cellAudioOutGetSoundAvailability")] = SysUtilHandler.CellAudioOutGetSoundAvailability,
                [NIdManager.GetNID("cellAudioOutConfigure")] = SysUtilHandler.CellAudioOutConfigure,
                [NIdManager.GetNID("cellAudioOutGetState")] = SysUtilHandler.CellAudioOutGetState,

                [NIdManager.GetNID("cellSysutilGetSystemParamInt")] = SysUtilHandler.CellSysutilGetSystemParamInt,
                [NIdManager.GetNID("cellSysutilGetSystemParamString")] = SysUtilHandler.CellSysutilGetSystemParamString,

                [NIdManager.GetNID("cellSaveDataUserAutoLoad")] = SysUtilHandler.CellSaveDataUserAutoLoad,
                [NIdManager.GetNID("cellSaveDataAutoLoad2")] = SysUtilHandler.CellSaveDataAutoLoad2,
                [NIdManager.GetNID("cellSaveDataAutoSave2")] = SysUtilHandler.CellSaveDataAutoSave2,

                [NIdManager.GetNID("cellMsgDialogOpen2")] = SysUtilHandler.CellMsgDialogOpen2,
                [NIdManager.GetNID("cellMsgDialogProgressBarSetMsg")] = SysUtilHandler.CellMsgDialogProgressBarSetMsg,
                [NIdManager.GetNID("cellMsgDialogProgressBarInc")] = SysUtilHandler.CellMsgDialogProgressBarInc,
                [NIdManager.GetNID("cellMsgDialogClose")] = SysUtilHandler.CellMsgDialogClose,

                [NIdManager.GetNID("cellSaveDataEnableOverlay")] = SysUtilHandler.CellSaveDataEnableOverlay,

                // CellSysModule
                [NIdManager.GetNID("cellSysmoduleLoadModule")] = CellSysModuleHandler.CellSysmoduleLoadModule,
                [NIdManager.GetNID("cellSysmoduleUnloadModule")] = CellSysModuleHandler.CellSysmoduleUnloadModule,
                [NIdManager.GetNID("cellSysmoduleIsLoaded")] = CellSysModuleHandler.CellSysmoduleIsLoaded,

                // CellPngDec
                [NIdManager.GetNID("cellPngDecCreate")] = CellPngDecHandler.CellPngDecCreate,
                [NIdManager.GetNID("cellPngDecOpen")] = CellPngDecHandler.CellPngDecOpen,
                [NIdManager.GetNID("cellPngDecReadHeader")] = CellPngDecHandler.CellPngDecReadHeader,
                [NIdManager.GetNID("cellPngDecSetParameter")] = CellPngDecHandler.CellPngDecSetParameter,
                [NIdManager.GetNID("cellPngDecDecodeData")] = CellPngDecHandler.CellPngDecDecodeData,
                [NIdManager.GetNID("cellPngDecClose")] = CellPngDecHandler.CellPngDecClose,
                [NIdManager.GetNID("cellPngDecDestroy")] = CellPngDecHandler.CellPngDecDestroy,

                // CellResc
                [NIdManager.GetNID("cellRescInit")] = CellRescHandler.CellRescInit,
                [NIdManager.GetNID("cellRescVideoOutResolutionId2RescBufferMode")] = CellRescHandler.CellRescVideoOutResolutionId2RescBufferMode,
                [NIdManager.GetNID("cellRescSetDsts")] = CellRescHandler.CellRescSetDsts,
                [NIdManager.GetNID("cellRescSetDisplayMode")] = CellRescHandler.CellRescSetDisplayMode,
                [NIdManager.GetNID("cellRescGetBufferSize")] = CellRescHandler.CellRescGetBufferSize,
                [NIdManager.GetNID("cellRescSetBufferAddress")] = CellRescHandler.CellRescSetBufferAddress,
                [NIdManager.GetNID("cellRescGcmSurface2RescSrc")] = CellRescHandler.CellRescGcmSurface2RescSrc,
                [NIdManager.GetNID("cellRescSetSrc")] = CellRescHandler.CellRescSetSrc,
                [NIdManager.GetNID("cellRescGetFlipStatus")] = CellRescHandler.CellRescGetFlipStatus,
                [NIdManager.GetNID("cellRescResetFlipStatus")] = CellRescHandler.CellRescResetFlipStatus,
                [NIdManager.GetNID("cellRescSetConvertAndFlip")] = CellRescHandler.CellRescSetConvertAndFlip,
                [NIdManager.GetNID("cellRescSetWaitFlip")] = CellRescHandler.CellRescSetWaitFlip,

                // CellGame
                [NIdManager.GetNID("cellGameBootCheck")] = CellGameHandler.CellGameBootCheck,
                [NIdManager.GetNID("cellGameContentPermit")] = CellGameHandler.CellGameContentPermit,
                [NIdManager.GetNID("cellGameGetParamInt")] = CellGameHandler.CellGameGetParamInt,
                [NIdManager.GetNID("cellGameGetParamString")] = CellGameHandler.CellGameGetParamString,
                [NIdManager.GetNID("cellGameDataCheck")] = CellGameHandler.CellGameDataCheck,
                [NIdManager.GetNID("cellGameGetDiscContentInfoUpdatePath")] = CellGameHandler.CellGameGetDiscContentInfoUpdatePath,
                [NIdManager.GetNID("cellGamePatchCheck")] = CellGameHandler.CellGamePatchCheck,

                // CellRtc
                [NIdManager.GetNID("cellRtcGetCurrentTick")] = CellRtcHandler.CellRtcGetCurrentTick,
                [NIdManager.GetNID("cellRtcGetCurrentClockLocalTime")] = CellRtcHandler.CellRtcGetCurrentClockLocalTime,

                // CellFs
                [NIdManager.GetNID("cellFsAioInit")] = CellFsHandler.CellFsAioInit,
                [NIdManager.GetNID("cellFsStat")] = CellFsHandler.CellFsStat,
                [NIdManager.GetNID("cellFsFstat")] = CellFsHandler.CellFsFstat,
                [NIdManager.GetNID("cellFsOpen")] = CellFsHandler.CellFsOpen,
                [NIdManager.GetNID("cellFsLseek")] = CellFsHandler.CellFsLseek,
                [NIdManager.GetNID("cellFsRead")] = CellFsHandler.CellFsRead,
                [NIdManager.GetNID("cellFsWrite")] = CellFsHandler.CellFsWrite,
                [NIdManager.GetNID("cellFsClose")] = CellFsHandler.CellFsClose,
                [NIdManager.GetNID("cellFsMkdir")] = CellFsHandler.CellFsMakedir,
                [NIdManager.GetNID("cellFsReaddir")] = CellFsHandler.CellFsReaddir,
                [NIdManager.GetNID("cellFsGetDirectoryEntries")] = CellFsHandler.CellFsGetDirectoryEntries,
                [NIdManager.GetNID("cellFsOpendir")] = CellFsHandler.CellFsOpenDir,
                [NIdManager.GetNID("cellFsClosedir")] = CellFsHandler.CellFsCloseDir,
                [NIdManager.GetNID("cellFsSdataOpen")] = CellFsHandler.CellFsSdataOpen,
                [NIdManager.GetNID("cellFsGetFreeSize")] = CellFsHandler.CellFsGetFreeSize,

                // SCENpTrophy
                [NIdManager.GetNID("sceNpTrophyInit")] = SceNPTrophyHandler.SCENpTrophyInit,
                [NIdManager.GetNID("sceNpTrophyCreateContext")] = SceNPTrophyHandler.SCENpTrophyCreateContext,
                [NIdManager.GetNID("sceNpTrophyCreateHandle")] = SceNPTrophyHandler.SCENpTrophyCreateHandle,
                [NIdManager.GetNID("sceNpTrophyGetRequiredDiskSpace")] = SceNPTrophyHandler.SCENpTrophyGetRequiredDiskSpace,
                [NIdManager.GetNID("sceNpTrophyRegisterContext")] = SceNPTrophyHandler.SCENpTrophyRegisterContext,
                [NIdManager.GetNID("sceNpTrophyGetGameInfo")] = SceNPTrophyHandler.SCENpTrophyGetGameInfo,
                [NIdManager.GetNID("sceNpTrophyGetTrophyUnlockState")] = SceNPTrophyHandler.SCENpTrophyGetTrophyUnlockState,
                [NIdManager.GetNID("sceNpTrophyUnlockTrophy")] = SceNPTrophyHandler.SCENpTrophyUnlockTrophy,

                // CellPad
                [NIdManager.GetNID("cellPadInit")] = CellPadHandler.CellPadInit,
                [NIdManager.GetNID("cellPadSetPortSetting")] = CellPadHandler.CellPadSetPortSetting,
                [NIdManager.GetNID("cellPadGetInfo2")] = CellPadHandler.CellPadGetInfo2,
                [NIdManager.GetNID("cellPadGetData")] = CellPadHandler.CellPadGetData,
                [NIdManager.GetNID("cellPadGetInfo")] = CellPadHandler.CellPadGetInfo,

                // SCENP
                [NIdManager.GetNID("sceNpInit")] = SceNPHandler.SCENpInit,
                [NIdManager.GetNID("sceNpScoreInit")] = SceNPHandler.SCENpScoreInit,
                [NIdManager.GetNID("sceNpManagerGetContentRatingFlag")] = SceNPHandler.SCENpManagerGetContentRatingFlag,
                [NIdManager.GetNID("sceNpBasicGetEvent")] = SceNPHandler.SCENpBasicGetEvent,
                [NIdManager.GetNID("sceNpManagerGetNpId")] = SceNPHandler.SCENpManagerGetNpId,
                [NIdManager.GetNID("sceNpManagerGetStatus")] = SceNPHandler.SCENpManagerGetStatus,
                [NIdManager.GetNID("sceNpScoreTerm")] = SceNPHandler.SCENpScoreTerm,
                [NIdManager.GetNID("sceNpDrmIsAvailable")] = SceNPHandler.SCENpDrmIsAvailable,
                [NIdManager.GetNID("sceNpBasicRegisterContextSensitiveHandler")] = SceNPHandler.SCENpBasicRegisterContextSensitiveHandler,
                [NIdManager.GetNID("sceNpManagerRegisterCallback")] = SceNPHandler.SCENpManagerRegisterCallback,

                // CellNetCtl
                [NIdManager.GetNID("cellNetCtlGetState")] = CellNetCtlHandler.CellNetCtlGetState,

                // CellSsl
                [NIdManager.GetNID("cellSslCertificateLoader")] = CellSslHandler.CellSslCertificateLoader,

                // CellIO
                [NIdManager.GetNID("cellMouseGetInfo")] = CellIOHandler.CellMouseGetInfo,
                [NIdManager.GetNID("cellPadPeriphGetInfo")] = CellIOHandler.CellPadPeriphGetInfo,

                // CellSysCache
                [NIdManager.GetNID("cellSysCacheMount")] = CellSysCache.CellSysCacheMount,

            }.ToImmutableDictionary();

            return moduleTable;
        }
    }
}
