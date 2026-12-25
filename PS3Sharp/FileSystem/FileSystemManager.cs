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

        private readonly MemoryManager _memoryManager;
        private readonly ConcurrentDictionary<int, GuestFile> _openFiles = new();
        private readonly ConcurrentDictionary<int, GuestDirectory> _openDirectories = new();
        private SfoLoader? _currentSFO;

        private static readonly ImmutableArray<string> _devices =
        [
            "/dev_hdd0", 
            "/dev_hdd1", 
            "/dev_flash", 
            "/dev_bdvd", 
            "/app_home", 
            "/disc_games"
        ];

        private readonly Dictionary<string, string> _mountedDevices = [];

        internal string CurrentContentDirectory { get; private set; } = string.Empty;
        internal string CurrentElfDirectory { get; private set; } = string.Empty;
        internal string CurrentSfoDirectory { get; private set; } = string.Empty;
        internal bool IsDiscGame { get; private set; } = false;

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
            // Create and mount devices
            foreach (string device in _devices)
            {
                switch (device)
                {
                    // Mount /app_home to USRDIR
                    case "/app_home":
                        Mount(device, Path.Combine(CurrentContentDirectory, "USRDIR"));
                        break;

                    // Mount /dev_bdvd to game root folder
                    case "/dev_bdvd":
                        if (IsDiscGame)
                        {
                            Mount(device, $"{Path.GetDirectoryName(CurrentContentDirectory)}");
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

        internal string GetHostPath(string guestPath)
        {
            // Assuming absolute paths 
            if (!IsGuestAbsolutePath(guestPath))
            {
                throw new Exception($"[FileSystemManager] path is not absolute -- path = {guestPath}");
            }
            
            // Root directory is emulator folder
            if (guestPath == "/")
            {
                return ".";
            }

            return GetMountedPath(guestPath);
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

        internal bool TryGetRequestedExecutable(out string elfPath)
        {
            elfPath = string.Empty;
            List<(string content, string elf)> executables = GetAllExecutables();

            if (executables.Count == 0)
            {
                Console.WriteLine($"Did not find executables");
                return false;
            }

            Console.WriteLine($"Select which executable to launch:");

            for (int i = 0; i < executables.Count; i++)
            {
                (string content, string elf) executable = executables[i];
                Console.WriteLine($@"{i}: {executable.elf}");
            }

            int index;

            while (true)
            {
                if (int.TryParse(Console.ReadLine(), out index))
                {
                    if (index < executables.Count)
                    {
                        break;
                    }
                }

                Console.WriteLine($"Invalid input, please try again");
            }

            (string content, string elf) = executables[index];

            CurrentContentDirectory = content;
            Console.WriteLine($"Content: {CurrentContentDirectory}");

            CurrentElfDirectory = elf;
            Console.WriteLine($"Elf: {CurrentElfDirectory}");

            string expectedSfoPath = Path.Combine(CurrentContentDirectory, "PARAM.SFO");
            CurrentSfoDirectory = File.Exists(expectedSfoPath) ? expectedSfoPath : string.Empty;

            if (CurrentSfoDirectory != string.Empty)
            {
                Console.WriteLine($"Sfo: {CurrentSfoDirectory}");
            }

            elfPath = CurrentElfDirectory;
            IsDiscGame = elfPath.StartsWith("disc_games") && elfPath.Contains("PS3_GAME");

            return true;
        }

        internal string GetCurrentTitleString()
        {
            if (TryGetCurrentSFO(out SfoLoader? sfo))
            {
                return sfo!.Title;
            }
            else
            {
                return Path.GetFileName(CurrentElfDirectory);
            }
        }

        internal string GetCurrentTitleID()
        {
            if (TryGetCurrentSFO(out SfoLoader? sfo))
            {
                return sfo!.TitleID;
            }
            else
            {
                return string.Empty;
            }
        }

        internal bool TryGetCurrentSFO(out SfoLoader? sfo)
        {
            bool success;

            if (_currentSFO == null)
            {
                success = TryLoadSFO();
            }
            else
            {
                success = true;
            }

            sfo = _currentSFO;
            return success;
        }

        internal void CreateDirectory(string path)
        {
            Directory.CreateDirectory(path);
        }

        internal void Mount(string guestDevice, string hostPath)
        {
            Trace.Assert(_devices.Contains(guestDevice));
            _mountedDevices[guestDevice] = hostPath;
            Console.WriteLine($"[FileSystemManager] Mounted: {guestDevice} to {hostPath}");
        }

        private bool TryLoadSFO()
        {
            if (!File.Exists(CurrentSfoDirectory))
            {
                return false;
            }

            _currentSFO = SfoLoader.LoadSFO(CurrentSfoDirectory);
            return true;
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
            return guestPath;
        }

        private static List<(string content, string elf)> GetAllExecutables()
        {
            List<(string content, string elf)> executables = [];

            SearchForExecutables(executables, "dev_hdd0");
            SearchForExecutables(executables, "disc_games");

            return executables;
        }

        private static void SearchForExecutables(List<(string content, string elf)> executables, string directoryPath)
        {
            List<string>? elfPaths = Directory.EnumerateFiles(directoryPath, "*.elf", SearchOption.AllDirectories).ToList();
            foreach (string elfPath in elfPaths)
            {
                string? content = Path.GetDirectoryName(Path.GetDirectoryName(elfPath));

                if (!string.IsNullOrEmpty(content))
                {
                    executables.Add((content, elfPath));
                }
            }
        }
    }
}