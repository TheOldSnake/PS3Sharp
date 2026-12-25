using PS3Sharp.Cell.Ppu;
using PS3Sharp.Cell.Ppu.Recompiler;
using PS3Sharp.Cell.Rsx;
using PS3Sharp.Cell.Spu;
using PS3Sharp.Elf;
using PS3Sharp.FileSystem;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS;
using PS3Sharp.OS.Modules;
using PS3Sharp.Prx;
using static PS3Sharp.Elf.ElfDefinitions;

namespace PS3Sharp
{
    internal sealed class Emulator : IDisposable
    {
        private readonly MainElfLoader _elfLoader;
        private readonly ModulePatcher _modulePatcher;
        private readonly MemoryManager _memoryManager;
        private readonly ThreadManager _threadManager;
        private readonly PrxManager _prxManager;
        private readonly FileSystemManager _fileSystemManager;

        private readonly RealitySynthesizer _rsx;
        private readonly CellGcmSys _gcm;
        private readonly EmulatorWindow _widnow;

        private readonly CellPad _cellPad;
        private readonly CellGame _cellGame;
        private readonly Lv2SyscallDispatcher _lv2SyscallDispatcher;
        private readonly PpuRecompiler _ppuRecompiler;

        internal Emulator()
        {
            SpuTables.InitializeStaticTables();

            _elfLoader            = new();
            _modulePatcher        = new();
            _memoryManager        = new();
            _ppuRecompiler        = new();
            _threadManager        = new(_memoryManager, _ppuRecompiler);
            _prxManager           = new(_memoryManager);
            _fileSystemManager    = new(_memoryManager);
            _widnow               = new(_threadManager, _fileSystemManager);
            _cellPad              = new(_memoryManager, _widnow.JoystickReader);
            _cellGame             = new(_memoryManager, _fileSystemManager);
            _rsx                  = _threadManager.CreateRSXThread(_widnow);
            _gcm                  = new(_memoryManager, _rsx);
            _lv2SyscallDispatcher = new(_prxManager, _modulePatcher, _threadManager, _memoryManager, _fileSystemManager, _gcm, _cellPad, _cellGame);
        }

        internal void RunEmulator()
        {
            if (_fileSystemManager.TryGetRequestedExecutable(out string elfPath))
            {
                RunExecutable(elfPath);
            }
        }

        private void RunExecutable(string elfPath)
        {
            _fileSystemManager.InitializeFileSystem();
            uint entryPointer = LoadExecutable(elfPath);
            _prxManager.LoadPRXLibraries(_modulePatcher);

            PpuThread ppu_main = _threadManager.CreateMainPPUThread(entryPointer, elfPath, _lv2SyscallDispatcher);
            _prxManager.InitializeLibraries(ppu_main);

            ppu_main.StartThread();
            _threadManager.WaitForProcessEnd();
            _threadManager.PrintExitCodes();
        }

        private uint LoadExecutable(string path)
        {
            // Load and patch elf
            BinaryReader reader = new(File.OpenRead(path));
            ElfHeader64 header = _elfLoader.LoadMainElf(reader, _memoryManager, out byte[]? tls);
            _memoryManager.SetTlsImage(tls);

            _modulePatcher.HandleMainElfImports(reader, header, _memoryManager, _elfLoader);
            ulong entry = header.e_entry;
            return (uint)entry;
        }

        public void Dispose()
        {
            _lv2SyscallDispatcher.Dispose();
            _threadManager.Dispose();
            _ppuRecompiler.Dispose();
            _memoryManager.Dispose();
        }
    }
}