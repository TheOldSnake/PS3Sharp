using PS3Sharp.Sfo;

namespace PS3Sharp.FileSystem
{
    internal sealed class ExecutableInfo
    {
        internal string ElfPath { get; }
        internal string ContentPath { get; }
        internal string SfoPath { get; }
        internal ParamSfo? Sfo { get; }
        internal string ExecutableTitle => Sfo?.Title ?? Path.GetFileName(ElfPath);
        internal string ExecutableId => Sfo?.TitleID ?? "000000000";
        internal bool IsDiscExecutable { get; }

        internal ExecutableInfo(string elfPath, string contentPath, string sfoPath)
        {
            ElfPath = elfPath;
            ContentPath = contentPath;
            SfoPath = sfoPath;
            IsDiscExecutable = elfPath.StartsWith("disc_games") && elfPath.Contains("PS3_GAME");

            if (!string.IsNullOrEmpty(sfoPath))
            {
                Sfo = SfoLoader.LoadSfo(sfoPath, printInfo: false);
            }
        }

        internal void PrintInfo()
        {
            Console.WriteLine($"Content: {ContentPath}");
            Console.WriteLine($"Elf: {ElfPath}");

            if (!string.IsNullOrEmpty(SfoPath))
            {
                Console.WriteLine($"Sfo: {SfoPath}");
            }
            else
            {
                Console.WriteLine($"Sfo: -Not found-");
            }
        }
    }
}
