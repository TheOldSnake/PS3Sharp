using PS3Sharp.Cell;
using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.FileSystem;
using PS3Sharp.GuestMemory;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.OS.Modules
{
    internal sealed class CellSysCache
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellSysCacheParam : IPS3Struct
        {
            internal CacheId Id;
            internal CachePath Path;
            private BigEndianGuestVoidPtr _reserved;
        };

        [InlineArray(32)]
        internal struct CacheId
        {
            private byte _data;
        };

        [InlineArray(1055)]
        internal struct CachePath
        {
            private byte _data;
        };

        private readonly MemoryManager _memoryManager;
        private readonly FileSystemManager _fileSystemManager;

        internal CellSysCache(MemoryManager memoryManager, FileSystemManager fileSystemManager)
        {
            _memoryManager = memoryManager;
            _fileSystemManager = fileSystemManager;
        }

        internal ulong CellSysCacheMount(PpuThread ppu)
        {
            GuestPtr<CellSysCacheParam> ptr = ppu.ReadArg<GuestPtr<CellSysCacheParam>>(Arg0);
            CellSysCacheParam cache = _memoryManager.Read<CellSysCacheParam>(ptr);

            // Do not include the null terminators
            string cacheId = Encoding.UTF8.GetString(cache.Id).TrimEnd('\0');
            string cachePath = Encoding.UTF8.GetString(cache.Path).TrimEnd('\0');

            string title = _fileSystemManager.GetCurrentTitleID();
            string cacheDirectory = $"dev_hdd1/caches/{title}-{cacheId}";

            _fileSystemManager.CreateDirectory(cacheDirectory);
            _fileSystemManager.Mount("/dev_hdd1", cacheDirectory);

            Console.WriteLine($"CellSysCacheMount: id = {cacheId} path = {cachePath}");
            return CellOk;
        }
    }
}
