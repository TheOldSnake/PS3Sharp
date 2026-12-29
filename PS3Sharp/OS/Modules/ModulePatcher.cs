using PS3Sharp.Cell;
using PS3Sharp.Cell.Ppu;
using PS3Sharp.Common;
using PS3Sharp.Elf;
using PS3Sharp.GuestMemory;
using PS3Sharp.OS.NId;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Elf.ElfDefinitions;
using static PS3Sharp.Elf.ElfLoader;

namespace PS3Sharp.OS.Modules
{
    internal sealed class ModulePatcher
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct PrxParam : IPS3Struct
        {
            internal BigEndian<uint> Size;
            internal BigEndian<uint> Magic;
            internal BigEndian<uint> Version;
            internal BigEndian<uint> Pad0;
            internal BigEndian<uint> LibEntStart;
            internal BigEndian<uint> LibEntEnd;
            internal BigEndian<uint> LibStubStart;
            internal BigEndian<uint> LibsSubEnd;
            internal BigEndian<ushort> Ver;
            internal BigEndian<ushort> Pad1;
            internal BigEndian<uint> Pad2;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct PrxStubHeader : IPS3Struct
        {
            internal byte SSize;
            internal byte SUnk0;
            internal BigEndian<ushort> SVersion;
            internal BigEndian<ushort> SUnk1;
            internal BigEndian<ushort> SImports;
            internal BigEndian<uint> SUnk2;
            internal BigEndian<uint> SUnk3;
            internal BigEndian<uint> SModuleName;
            internal BigEndian<uint> SNid;
            internal BigEndian<uint> SText;
            internal BigEndian<uint> SUnk4;
            internal BigEndian<uint> SUnk5;
            internal BigEndian<uint> SUnk6;
            internal BigEndian<uint> SUnk7;
        }

        internal const ushort ModuleCallSysId = 0x7C7C;
        internal const uint ModuleCallLev = 0x24;
        internal const uint ModuleCallLevMask = 0xFE;
        private readonly List<ModuleStubInfo> Stubs = [];

        internal static bool IsModuleCallLinking(uint lev) => (lev & 1) != 0;

        internal void PatchModuleCall(string moduleName, string functionName, uint nid, uint stubCodeAddress, MemoryManager memoryManager)
        {
            uint patchAddress = WriteStub(stubCodeAddress, memoryManager, out bool isLinking);
            ModuleStubInfo stubInfo = new(moduleName, functionName, nid, stubCodeAddress, patchAddress, isLinking);
            Stubs.Add(stubInfo);
        }

        internal void HandleMainElfImports(BinaryReader reader, ElfHeader64 mainHeader, MemoryManager memoryManager, ElfLoader elfLoader)
        {
            if (!TryFindProgram(reader, ref mainHeader, ElfDefinitions.PrxParam, out ProgramHeader64 prxProgram))
            {
                Console.WriteLine($"[ModulePatcher] Can't find PRX_PARAM program");
                return;
            }

            ulong offs = prxProgram.p_offset;
            PrxParam prx = ReadElfStruct<PrxParam>(reader, (long)offs);

            uint sizeOfStubHeader = (uint)Unsafe.SizeOf<PrxStubHeader>();
            uint spanLength = (prx.LibsSubEnd - prx.LibStubStart) / sizeOfStubHeader;

            ReadOnlySpan<PrxStubHeader> moduleStubs = memoryManager.ReadArray<PrxStubHeader>(prx.LibStubStart, (int)spanLength);
            ImportModules(moduleStubs, memoryManager);
        }

        internal ModuleStubInfo GetModuleInfo(uint stubAddress)
        {
            foreach (ModuleStubInfo info in Stubs)
            {
                if (info.PatchAddress == stubAddress)
                {
                    return info;
                }
            }

            throw new InvalidOperationException($"Cannot find module at stub {stubAddress:X8}");
        }

        private void ImportModules(ReadOnlySpan<PrxStubHeader> moduleStubs, MemoryManager memoryManager)
        {
            int length = moduleStubs.Length;

            for (int i = 0; i < length; i++)
            {
                PrxStubHeader moduleStub = moduleStubs[i];
                string moduleName = memoryManager.ReadString(moduleStub.SModuleName);
                Console.WriteLine($"Module Import: {moduleName}");

                ReadOnlySpan<BigEndian<uint>> nids = memoryManager.ReadArray<BigEndian<uint>>(moduleStub.SNid, moduleStub.SImports);
                ReadOnlySpan<BigEndian<uint>> stubCodeAddresses = memoryManager.ReadArray<BigEndian<uint>>(moduleStub.SText, moduleStub.SImports);
                ImportFunctions(moduleName, nids, stubCodeAddresses, memoryManager);
            }
        }

        private void ImportFunctions(string moduleName, ReadOnlySpan<BigEndian<uint>> nids, ReadOnlySpan<BigEndian<uint>> stubCodeAddresses, MemoryManager memoryManager)
        {
            if (nids.Length != stubCodeAddresses.Length)
            {
                // Should never happen
                throw new InvalidOperationException("nids.Length != stubCodeAddresses.Length");
            }

            int length = nids.Length;

            for (int i = 0; i < length; i++)
            {
                uint nid = nids[i];
                uint stubCodeAddress = stubCodeAddresses[i];

                string functionName = NIdManager.NIDList.GetValueOrDefault(nid, "unknown_function");
                PatchModuleCall(moduleName, functionName, nid, stubCodeAddress, memoryManager);

                Console.WriteLine("Main ELF Function Import: {0,-30} stub at 0x{1,8:X8}", functionName, stubCodeAddress);
            }
        }

        private static uint WriteStub(uint stubAddress, MemoryManager memoryManager, out bool isLinking)
        {
            // Find the jump instruction address
            uint jumpAddress = FindBctr(stubAddress, memoryManager, out isLinking);

            // Replace the jump with a syscall with special lev, the lev also indicates whether the call is linking or not
            // According to the docs, lev values greater than 1 are reserved, so this should be safe
            //
            // Also append a blr instruction after the syscall if the call is not linking
            // to return to the original caller and not the stub

            uint lev = ModuleCallLev | (isLinking ? 1U : 0U);
            uint sc = 0x44000002 | (lev << 5);
            uint blr = 0x4E800020;

            if (isLinking)
            {
                memoryManager.Write<BigEndian<uint>>(jumpAddress, sc);
                return jumpAddress;
            }
            else
            {
                memoryManager.Write<BigEndian<uint>>(jumpAddress - 4, sc);
                memoryManager.Write<BigEndian<uint>>(jumpAddress, blr);
                return jumpAddress - 4;
            }
        }

        private static uint FindBctr(uint address, MemoryManager memoryManager, out bool isLinking)
        {
            // Find bctr or bctrl (there may be other types)
            // We check a maximum of 32 instructions - a typical module call is around 8 instructions

            uint currentAddress = address;

            for (int i = 0; i < 32; i++)
            {
                PpuInstruction instruction = new()
                {
                    Raw = memoryManager.Read<BigEndian<uint>>(currentAddress),
                };

                if (instruction.Op == Op.G13 && instruction.G13 == G13.Bcctr)
                {
                    // Set whether it is linking
                    isLinking = (instruction.Raw & 1) != 0;
                    return currentAddress;
                }
                else if (instruction.Op == Op.Branch) // TODO: regular branch?
                {
                    throw new NotImplementedException($"[ModulePatcher] Br");
                }
                else if (instruction.Op == Op.Sc)   // TODO: already patched?
                {
                    throw new NotImplementedException($"[ModulePatcher] Sc");
                }

                currentAddress += 4;
            }

            throw new InvalidOperationException($"[ModulePatcher] Can't find Bctr!");
        }

        private PrxParam ReadPRXParam(BinaryReader reader)
        {
            Span<byte> buffer = stackalloc byte[Unsafe.SizeOf<PrxParam>()];
            reader.ReadExactly(buffer);
            return MemoryMarshal.Read<PrxParam>(buffer);
        }

        internal void PrintPRXParam(PrxParam p)
        {
            Console.WriteLine("PRXParam:");
            Console.WriteLine($"size         = 0x{p.Size:X8}");
            Console.WriteLine($"magic        = 0x{p.Magic:X8}");
            Console.WriteLine($"version      = 0x{p.Version:X8}");
            Console.WriteLine($"pad0         = 0x{p.Pad0:X8}");
            Console.WriteLine($"libentstart  = 0x{p.LibEntStart:X8}");
            Console.WriteLine($"libentend    = 0x{p.LibEntEnd:X8}");
            Console.WriteLine($"libstubstart = 0x{p.LibStubStart:X8}");
            Console.WriteLine($"libstubend   = 0x{p.LibsSubEnd:X8}");
            Console.WriteLine($"ver          = 0x{p.Ver:X4}");
            Console.WriteLine($"pad1         = 0x{p.Pad1:X4}");
            Console.WriteLine($"pad2         = 0x{p.Pad2:X8}");
        }
    }
}
