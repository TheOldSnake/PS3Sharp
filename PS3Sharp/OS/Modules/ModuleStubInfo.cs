namespace PS3Sharp.OS.Modules
{
    internal readonly struct ModuleStubInfo
    {
        // This is not a PS3 struct
        // It is used to make identifying patched module calls easier
        internal readonly string ModuleName { get; }
        internal readonly string FunctionName { get; }
        internal readonly uint NId { get; }
        internal readonly uint StubAddress { get; }         // Address of the beginning of the block
        internal readonly uint PatchAddress { get; }        // Address of the patched code
        internal readonly bool IsLinking { get; }           // Links lr

        internal ModuleStubInfo(string moduleName, string functionName, uint nid, uint stubAddress, uint patchAddress, bool isLinking)
        {
            ModuleName = moduleName;
            FunctionName = functionName;
            NId = nid;
            StubAddress = stubAddress;
            PatchAddress = patchAddress;
            IsLinking = isLinking;
        }
    }
}