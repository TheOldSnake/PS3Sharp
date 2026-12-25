using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.Sfo;
using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using static PS3Sharp.Cell.ErrorCode;
using static PS3Sharp.OS.Syscall.SysFs;

namespace PS3Sharp.FileSystem
{
    internal sealed partial class FileSystemManager
    {
        internal static readonly bool AllowWrites = false; // TODO: Make it configurable

        private static readonly ImmutableArray<string> _devices =
        [
            "/dev_hdd0",
            "/dev_hdd1",
            "/dev_flash",
            "/dev_bdvd",
            "/app_home",
            "/disc_games"
        ];

        private readonly MemoryManager _memoryManager;
        private readonly ConcurrentDictionary<int, GuestFile> _openFiles = new();
        private readonly ConcurrentDictionary<int, GuestDirectory> _openDirectories = new();
        private readonly Dictionary<string, string> _mountedDevices = [];
        private readonly List<ExecutableInfo> _executables = GetAllExecutables();
        private ExecutableInfo? _selectedExecutable;

        internal FileSystemManager(MemoryManager memoryManager)
        {
            _memoryManager = memoryManager;
            
            foreach (string device in _devices)
            {
                string rawName = device[1..];
                Directory.CreateDirectory(rawName);
            }
        }

        internal void InitializeFileSystem()
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");

            // Create and mount devices
            foreach (string device in _devices)
            {
                switch (device)
                {
                    // Mount /app_home to USRDIR
                    case "/app_home":
                        Mount(device, Path.Combine(_selectedExecutable.ContentPath, "USRDIR"));
                        break;

                    // Mount /dev_bdvd to game root folder
                    case "/dev_bdvd":
                        if (_selectedExecutable.IsDiscExecutable)
                        {
                            Mount(device, $"{Path.GetDirectoryName(_selectedExecutable.ContentPath)}");
                        }
                        break;

                    // Mount /dev_name to dev_name
                    default:
                        Mount(device, device[1..]);
                        break;
                }
            }
        }

        // Helpers
        internal static bool IsDirectory(string path) => Directory.Exists(path);

        internal bool IsDirectoryOpen(int fd) => _openDirectories.ContainsKey(fd);

        internal bool IsDirectoryOpen(string path) => _openDirectories.Values.Any(f => f.Path == path);

        internal bool TryGetDirectory(int fd, [NotNullWhen(true)] out GuestDirectory? directory) => _openDirectories.TryGetValue(fd, out directory);

        internal static bool IsFile(string path) => File.Exists(path);

        internal bool IsFileOpen(int fd) => _openFiles.ContainsKey(fd);

        internal bool IsFileOpen(string path) => _openFiles.Values.Any(f => f.FilePath == path);

        internal static bool IsEncryptedFile(string path) => path.EndsWith(".edat", StringComparison.OrdinalIgnoreCase) || path.EndsWith(".sdat", StringComparison.OrdinalIgnoreCase);

        internal static bool HasBeenDecrypted(string path) => File.Exists(path + ".unedat");

        internal bool TryGetFile(int fd, [NotNullWhen(true)] out GuestFile? file) => _openFiles.TryGetValue(fd, out file);

        internal static bool IsGuestAbsolutePath(string guestPath) => guestPath.StartsWith('/');

        internal string GetHostPath(string guestPath, out ulong error)
        {
            // Assuming always absolute paths 
            if (string.IsNullOrEmpty(guestPath) || !IsGuestAbsolutePath(guestPath))
            {
                error = CellENoEnt;
                return string.Empty;
            }

            // Root directory is emulator folder
            string hostPath = guestPath == "/" ? "." : GetMountedPath(guestPath);

            error = CellOk;
            return hostPath;
        }

        internal string GetGuestPath(string hostPath)
        {
            // Convert path\to\dir into /path/to/dir

            // Replace \ with /
            string path = hostPath.Replace('\\', '/');

            // Append / for an absolute path
            if (path[0] != '/')
            {
                path = $"/{path}";
            }

            return path;
        }

        internal static ulong GetFileSize(string filePath)
        {
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("File not found", filePath);
            }

            FileInfo fileInfo = new(filePath);
            return (ulong)fileInfo.Length; // size in bytes
        }

        internal static ulong GetDirectorySize(string directoryPath)
        {
            if (!Directory.Exists(directoryPath))
            {
                throw new DirectoryNotFoundException($"Directory not found: {directoryPath}");
            }

            DirectoryInfo dir = new(directoryPath);
            return (ulong)dir.GetFiles("*", SearchOption.AllDirectories).Sum(file => file.Length);
        }

        internal ulong OpenFile(string hostPath, int fd, uint ownerThread, uint flags)
        {
            // Error if it's a directory
            if (IsDirectory(hostPath))
            {
                return CellEIsDir;
            }

            // Error if the file does not exist (and create flag is not set)
            bool exists = IsFile(hostPath);
            bool create = (flags & OCreat) != 0;

            if (!(exists || create))
            {
                return CellENoEnt;
            }

            // Open file
            GuestFile file = new(hostPath, fd, ownerThread, flags);
            _openFiles.TryAdd(fd, file);
            return CellOk;
        }

        internal ulong OpenDirectory(string hostPath, int fd, uint ownerThread)
        {
            // Error if it's a file
            if (IsFile(hostPath))
            {
                return CellENotDir;
            }

            // Error if the directory does not exist
            if (!IsDirectory(hostPath))
            {
                return CellENoEnt;
            }

            // Open directory
            GuestDirectory directory = new(hostPath, fd, ownerThread);
            _openDirectories.TryAdd(fd, directory);

            return CellOk;
        }

        internal void CloseFile(int fd)
        {
            _openFiles.Remove(fd, out GuestFile? file);
            file?.Close();
        }

        internal void CloseDirectory(int fd)
        {
            _openDirectories.Remove(fd, out _);
        }

        internal long Seek(int fd, long offset, int mode)
        {
            if (mode < 0 || mode > 2)
            {
                throw new InvalidOperationException($"[FileSystemManager] Invalid seek mode: {mode}");
            }

            if (_openFiles.TryGetValue(fd, out GuestFile? file))
            {
                return file.Seek(offset, (SeekOrigin)mode);
            }
            else
            {
                throw new InvalidOperationException("[FileSystemManager] file was not open!");
            }
        }

        internal ulong Read(int fd, ulong nbytes, GuestVoidPtr destinationBuffer)
        {
            if (nbytes > int.MaxValue)
            {
                throw new Exception($"[FileSystemManager] Read amount is too large: {nbytes}");
            }

            unsafe
            {
                Span<byte> nativeBuffer = _memoryManager.CreateByteSpan(destinationBuffer, (int)nbytes);

                if (_openFiles.TryGetValue(fd, out GuestFile? file))
                {
                    try
                    {
                        // Read directly into the buffer
                        file.ReadExactly(nativeBuffer);
                    }
                    catch (EndOfStreamException e)
                    {
                        // Might be incorrect
                        Console.WriteLine($"[FileSystemManager] Reached end of stream");
                        return 0;
                    }
                }
                else
                {
                    throw new InvalidOperationException("[FileSystemManager] file was not open!");
                }
            }

            //Return number of bytes read
            return nbytes;
        }

        internal ulong Write(int fd, int nBytes, GuestVoidPtr sourceBuffer)
        {
            if (_openFiles.TryGetValue(fd, out GuestFile? file))
            {
                if (AllowWrites)
                {
                    unsafe
                    {
                        Span<byte> nativeBuffer = _memoryManager.CreateByteSpan(sourceBuffer, nBytes);
                        file.Write(nativeBuffer);
                    }
                }
                else
                {
                    Console.WriteLine($"[FileSystemManager] Ignored write to {file?.FilePath}");
                }
            }

            return (ulong)nBytes;
        }

        internal ulong ReadDirectory(int fd, out CellFsDirent dirent)
        {
            if (_openDirectories.TryGetValue(fd, out GuestDirectory? directory))
            {
                return directory.ReadNextEntry(out dirent);
            }
            else
            {
                throw new InvalidOperationException("[FileSystemManager] Directory was not open!");
            }
        }

        internal void CreateDirectory(string path)
        {
            Directory.CreateDirectory(path);
        }

        internal bool TryGetRequestedExecutable(out string elfPath)
        {
            if (_executables.Count == 0)
            {
                Console.WriteLine($"Did not find executables!");
                elfPath = string.Empty;
                return false;
            }

            Console.WriteLine($"Select which executable to launch:");

            for (int i = 0; i < _executables.Count; i++)
            {
                ExecutableInfo executable = _executables[i];
                Console.WriteLine($@"{i,-4}: [{executable.ExecutableId}] {executable.ExecutableTitle}");
            }

            int index;

            while (true)
            {
                if (int.TryParse(Console.ReadLine(), out index))
                {
                    if (index < _executables.Count && index >= 0)
                    {
                        break;
                    }
                }

                Console.WriteLine($"Invalid input, please try again");
            }

            _selectedExecutable = _executables[index];
            elfPath = _selectedExecutable.ElfPath;
            return true;
        }

        internal void Mount(string guestDevice, string hostPath)
        {
            Trace.Assert(_devices.Contains(guestDevice));
            _mountedDevices[guestDevice] = hostPath;
            Console.WriteLine($"[FileSystemManager] Mounted: {guestDevice} to {hostPath}");
        }

        internal string GetCurrentTitleContentPath()
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");
            return _selectedExecutable.ContentPath;
        }

        internal string GetCurrentTitleElfPath()
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");
            return _selectedExecutable.ElfPath;
        }

        internal string GetCurrentTitleString()
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");
            return _selectedExecutable.ExecutableTitle;
        }

        internal string GetCurrentTitleId()
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");
            return _selectedExecutable.ExecutableId;
        }

        internal bool TryGetCurrentSfo([NotNullWhen(true)] out ParamSfo? sfo)
        {
            Trace.Assert(_selectedExecutable != null, $"[FileSystemManager] No executable was selected!");
            sfo = _selectedExecutable?.Sfo;
            return sfo != null;
        }

        private string GetMountedPath(string guestPath)
        {
            foreach (string device in _devices)
            {
                if (guestPath.StartsWith(device) && _mountedDevices.TryGetValue(device, out string? mountedPath))
                {
                    return guestPath.Replace(device, mountedPath);
                }
            }

            // If no mounted device found use the path as is
            // TODO: return an error

            return guestPath;
        }

        private static List<ExecutableInfo> GetAllExecutables()
        {
            List<ExecutableInfo> executables = [];

            SearchForExecutables(executables, "dev_hdd0");
            SearchForExecutables(executables, "disc_games");

            return executables;
        }

        private static void SearchForExecutables(List<ExecutableInfo> executables, string directoryPath)
        {
            List<string>? elfPaths = Directory.EnumerateFiles(directoryPath, "*.elf", SearchOption.AllDirectories).ToList();
            foreach (string elfPath in elfPaths)
            {
                string? content = Path.GetDirectoryName(Path.GetDirectoryName(elfPath));

                if (!string.IsNullOrEmpty(content))
                {
                    string expectedSfoPath = Path.Combine(content, "PARAM.SFO");
                    string sfoPath = File.Exists(expectedSfoPath) ? expectedSfoPath : string.Empty;

                    executables.Add(new ExecutableInfo(elfPath, content, sfoPath));
                }
            }
        }
    }
}