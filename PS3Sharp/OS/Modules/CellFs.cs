using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.FileSystem;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.Syscall;
using System.Runtime.CompilerServices;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;
using static PS3Sharp.OS.Syscall.SysFs;

namespace PS3Sharp.OS.Modules
{
    internal sealed class CellFs
    {
        private readonly MemoryManager _memoryManager;
        private readonly SysFs _sysFs;

        internal CellFs(MemoryManager memoryManager, SysFs sysFs)
        {
            _memoryManager = memoryManager;
            _sysFs = sysFs;
        }

        // Dispatch the calls to sysFs handler
        internal ulong CellFsAioInit(PpuThread ppu) => _sysFs.SysFsAioInit(ppu);

        internal ulong CellFsStat(PpuThread ppu) => _sysFs.SysFsStat(ppu);

        internal ulong CellFsFstat(PpuThread ppu) => _sysFs.SysFsFstat(ppu);

        internal ulong CellFsOpen(PpuThread ppu) => _sysFs.SysFsOpen(ppu);

        internal ulong CellFsLseek(PpuThread ppu) => _sysFs.SysFsLseek(ppu);

        internal ulong CellFsRead(PpuThread ppu) => _sysFs.SysFsRead(ppu);  // Note: There is a slight difference

        internal ulong CellFsWrite(PpuThread ppu) => _sysFs.SysFsWrite(ppu);

        internal ulong CellFsClose(PpuThread ppu) => _sysFs.SysFsClose(ppu);

        internal ulong CellFsMakedir(PpuThread ppu) => _sysFs.SysFsMkDir(ppu);

        internal ulong CellFsReaddir(PpuThread ppu) => _sysFs.SysFsReadDir(ppu);

        internal ulong CellFsOpenDir(PpuThread ppu) => _sysFs.SysFsOpenDir(ppu);

        internal ulong CellFsCloseDir(PpuThread ppu) => _sysFs.SysFsCloseDir(ppu);

        internal ulong CellFsSdataOpen(PpuThread ppu)
        {
            int flags = ppu.ReadArg<int>(Arg1);

            if (flags != ORdonly)
            {
                return CellEInval;
            }

            return _sysFs.SysFsOpen(ppu);
        }

        internal ulong CellFsGetFreeSize(PpuThread ppu)
        {
            GuestVoidPtr path_ptr = ppu.ReadArg<GuestVoidPtr>(Arg0);
            GuestPtr<BigEndian<uint>> block_size_ptr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg1);
            GuestPtr<BigEndian<ulong>> block_cnt_ptr = ppu.ReadArg<GuestPtr<BigEndian<ulong>>>(Arg2);

            _memoryManager.Write<BigEndian<uint>>(block_size_ptr, 4096);
            _memoryManager.Write<BigEndian<ulong>>(block_cnt_ptr, 5242880); // 20gb / 4096

            return CellOk;
        }

        internal ulong CellFsGetDirectoryEntries(PpuThread ppu)
        {
            int fd = ppu.ReadArg<int>(Arg0);
            GuestPtr<CellFsDirent> direentPtr = ppu.ReadArg<GuestPtr<CellFsDirent>>(Arg1);
            int size = ppu.ReadArg<int>(Arg2);
            GuestPtr<int> dataCountPtr = ppu.ReadArg<GuestPtr<int>>(Arg3);

            int entriesCount = size / Unsafe.SizeOf<CellFsDirent>();
            int readCount = 0;
            uint offset = 0;

            for (int i = 0; i < entriesCount; i++)
            {
                ulong bytesRead = _sysFs.FileSystemManager.ReadDirectory(fd, out CellFsDirent dirent);

                // Break if we reached the end
                if (bytesRead == 0)
                {
                    break;
                }

                _memoryManager.Write(direentPtr + offset, dirent);
                offset += (uint)bytesRead;
                readCount++;
            }

            _memoryManager.Write(dataCountPtr, readCount);
            return CellOk;
        }
    }
}