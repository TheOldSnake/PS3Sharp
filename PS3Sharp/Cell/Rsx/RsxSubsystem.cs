using PS3Sharp.FileSystem;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Modules;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed class RsxSubsystem
    {
        public RealitySynthesizer Rsx { get; }
        public CellGcmSys Gcm { get; }
        public EmulatorWindow Widnow { get; }

        public RsxSubsystem(ThreadManager threadManager, MemoryManager memoryManager, FileSystemManager fileSystemManager)
        {
            // TODO:
            // Remove RSX → CellGcmSysHandler dependency by moving the required GCM state into RSX and synchronizing it through explicit setters.

            Widnow = new(threadManager, fileSystemManager);
            Gcm = new(memoryManager);
            Rsx = threadManager.CreateRSXThread(Widnow, Gcm);
            Gcm.SetRSX(Rsx);
        }
    }
}
