using PS3Sharp.Cell;
using PS3Sharp.Cell.Ppu;
using PS3Sharp.Cell.Rsx;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.Arguments;
using static PS3Sharp.Cell.ErrorCode;
using static PS3Sharp.Cell.Rsx.RealitySynthesizer;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.OS.Modules
{
    internal sealed partial class CellGcmSys
    {
        // Config
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellGcmConfig : IPS3Struct
        {
            internal BigEndian<uint> LocalAddress;       // Pointer to RSX local memory
            internal BigEndian<uint> IOAddress;          // Pointer to IO memory
            internal BigEndian<uint> LocalMemorySize;
            internal BigEndian<uint> IOMemorySize;
            internal BigEndian<uint> MemoryFrequency;
            internal BigEndian<uint> CoreFrequency;
        }

        // Ctx
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellGcmCtxData : IPS3Struct
        {
            internal BigEndian<uint> Begin;       // Start address of the command buffer
            internal BigEndian<uint> End;         // End address of the command buffer
            internal BigEndian<uint> Current;     // Current address within the command buffer
            internal BigEndian<uint> Callback;    // Callback function that is called when "Current" reaches "End"

            internal readonly uint GetCtxCommandBufferIndex(in CellGcmConfig config) => (Begin - (config.IOAddress + 4096)) / CommandBufferSize;
            internal void SetCtxCommandBufferIndex(in CellGcmConfig config, uint index)
            {
                uint start = config.IOAddress + 4096 + (index * CommandBufferSize);
                uint end = start + CommandBufferSize - 4;

                Begin = start;
                End = end;
                Current = Begin;
            }
        }

        // Ctrl
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellGcmCtrl : IPS3Struct
        {
            internal BigEndian<uint> Put;        // Put register -- Start offset in command buffer
            internal BigEndian<uint> Get;        // Get register -- Current offset in command buffer
            internal BigEndian<uint> Ref;		 // Ref register. Initial value is 0xFFFFFFFF
        }

        // Display buffer
        [StructLayout(LayoutKind.Sequential)]
        internal struct CellGcmDisplayBuffer : IPS3Struct
        {
            internal BigEndian<uint> Offset;
            internal BigEndian<uint> Pitch;
            internal BigEndian<uint> Width;
            internal BigEndian<uint> Height;
        }

        private static ReadOnlySpan<uint> TiledPitchesTable => 
        [
            0x00000000, 0x00000200, 0x00000300, 0x00000400,
            0x00000500, 0x00000600, 0x00000700, 0x00000800,
            0x00000A00, 0x00000C00, 0x00000D00, 0x00000E00,
            0x00001000, 0x00001400, 0x00001800, 0x00001A00,
            0x00001C00, 0x00002000, 0x00002800, 0x00003000,
            0x00003400, 0x00003800, 0x00004000, 0x00005000,
            0x00006000, 0x00006800, 0x00007000, 0x00008000,
            0x0000A000, 0x0000C000, 0x0000D000, 0x0000E000,
            0x00010000
        ];

        private static ReadOnlySpan<uint> CallbackCode =>
        [
            0x39600000 | RsxCallbackSysId,       // li r11, RSXCallbackSysID
            0x44000002,                          // syscall
            0x4e800020,                          // return
        ];

        // Constants
        internal const uint RsxCallbackSysId = 0x4444;
        private const uint LabelsSize = 0x10 * 256;
        private const uint ReportAreaSize = 2048 * 16;

        private const uint DefaultSegmentWordSize = 0x2000;
        private const uint CommandBufferSize = 32 * 1024;
        private const uint DefaultCommandWordSize = 0x20000;

        private static uint _configSize = (uint)Unsafe.SizeOf<CellGcmConfig>();
        private static uint _ctrlSize = (uint)Unsafe.SizeOf<CellGcmCtrl>();
        private static uint _ctxSize = (uint)Unsafe.SizeOf<CellGcmCtxData>();
        private static uint _displayBufferSize = (uint)Unsafe.SizeOf<CellGcmCtxData>();
        private static uint _displayBufferArraySize = _displayBufferSize * 8;

        private readonly MemoryManager _memoryManager;
        private RealitySynthesizer _rsx;

        // Pointers
        private GuestPtr<CellGcmConfig> _gcmConfigPtr;
        private GuestPtr<CellGcmCtxData> _gcmCtxPtr;
        private GuestPtr<CellGcmCtrl> _gcmCtrlPtr;
        private GuestPtr<BigEndian<ulong>> _labelsPtr;
        private GuestPtr<CellGcmCtxData> _defaultCtxPtr;
        private GuestPtr<CellGcmDisplayBuffer> _displayBuffersPtr;
        private GuestPtr<BigEndian<ulong>> _reportsPtr;

        // Offset table
        private CellGcmOffsetTable _offsetTable;

        // Total number of command buffers
        private uint _commandBuffersCount;

        internal CellGcmSys(MemoryManager memoryManager, RealitySynthesizer rsx)
        {
            _memoryManager = memoryManager;
            _rsx = rsx;
        }

        internal ulong CellGcmInitBody(PpuThread ppu)
        {
            uint ctxPtr = ppu.ReadArg<uint>(Arg0);
            uint CmdSize = ppu.ReadArg<uint>(Arg1);
            uint ioSize = ppu.ReadArg<uint>(Arg2);
            uint ioAddr = ppu.ReadArg<uint>(Arg3);

            AllocateGcmMemory(ppu);
            _defaultCtxPtr = ctxPtr;

            // Initialize Rsx
            GuestVoidPtr vram = _rsx.InitializeRsx(ppu, _gcmConfigPtr, _gcmCtrlPtr, _gcmCtxPtr, _labelsPtr, _displayBuffersPtr, _reportsPtr);

            // Create callback code
            GuestVoidPtr callback = CreateGcmCallback();

            // Initialize CellGcmConfig
            CellGcmConfig config = new()
            {
                LocalMemorySize = VramSize,
                LocalAddress = vram.Address,
                IOAddress = ioAddr,
                IOMemorySize = ioSize,
                MemoryFrequency = 650000000,
                CoreFrequency = 500000000
            };

            // Initialize CellGcmCtxData
            CellGcmCtxData ctx = new()
            {
                Begin = ioAddr + 4096,
                End = ioAddr + CommandBufferSize - 4,
                Current = ioAddr + 4096,
                Callback = callback.Address
            };

            // Initialize offset table
            InitOffsetTable(in config);

            // Write to memory
            _memoryManager.Write(_gcmConfigPtr, config);
            _memoryManager.Write(_gcmCtxPtr, ctx);
            _memoryManager.Write<BigEndian<uint>>(ctxPtr, _gcmCtxPtr.Address);

            // Start RSX thread
            _rsx.StartThread();
            _commandBuffersCount = CmdSize / CommandBufferSize;

            Console.WriteLine($"[CellGcmSys] _cellGcmInitBody ctx = {ctxPtr:X8} cmd_size = {CmdSize:X} io_size = {ioSize:X} io_addr = {ioAddr:X8} numberOfCommandBuffers = {_commandBuffersCount}");
            return CellOk;
        }

        internal ulong CellGcmSetDefaultCommandBuffer(PpuThread ppu)
        {
            uint ptr = _gcmCtxPtr;
            _memoryManager.Write<BigEndian<uint>>(_defaultCtxPtr, ptr);
            Console.WriteLine($"[CellGcmSys] cellGcmSetDefaultCommandBuffer");
            return CellOk;
        }

        internal GuestVoidPtr CreateGcmCallback()
        {
            uint size = (uint)(CallbackCode.Length * sizeof(uint));
            MemoryManager.MemoryBlock callback = _memoryManager.Allocator.AllocateHeapMemory(size);
            uint codeAddress = callback.VirtualAddress;

            // Write the code address in the first word, the ppu code loads this word and jumps to its value
            _memoryManager.Write<BigEndian<uint>>(codeAddress + 0, codeAddress + 4);
            codeAddress += 4;

            // Copy code to memory
            for (int i = 0; i < CallbackCode.Length; i++)
            {
                _memoryManager.Write<BigEndian<uint>>(codeAddress, CallbackCode[i]);
                codeAddress += 4;
            }

            return callback.VirtualAddress;
        }

        internal ulong CellGcmCallback(PpuThread ppu)
        {
            // CellGcmCallback syscall 
            GuestPtr<CellGcmCtxData> ctxPtr = ppu.ReadArg<GuestPtr<CellGcmCtxData>>(Arg0);
            CellGcmCtxData ctx = _memoryManager.Read<CellGcmCtxData>(ctxPtr);
            CellGcmConfig config = _memoryManager.Read<CellGcmConfig>(_gcmConfigPtr);

            // Flush Rsx remaining commands
            uint currentCtx = ctx.Current;               // Save the address of the last command

            if (_rsx.RsxTryFlush(currentCtx))
            {
                _rsx.CommandBufferCompletedEvent.Wait(); // Wait for Rsx
            }

            // Go to next command buffer if we did not reach the last one
            // otherwise reset to the first command buffer
            uint currentCommandBuffer = ctx.GetCtxCommandBufferIndex(in config);
            uint nextCommandBuffer = currentCommandBuffer + 1;

            if (nextCommandBuffer >= _commandBuffersCount)
            {
                nextCommandBuffer = 0;
            }

            ctx.SetCtxCommandBufferIndex(in config, nextCommandBuffer);

            // Inject a Jump command to the new location as the last command of the current stream
            uint jump = 0x20000000 | _rsx.AddressToOffset(ctx.Begin);
            _memoryManager.Write<BigEndian<uint>>(currentCtx, jump);

            // Writeback context
            _memoryManager.Write(ctxPtr, ctx);

            //Console.WriteLine($"CellGcmCallback");
            return CellOk;
        }

        internal ulong CellGcmGetConfiguration(PpuThread ppu)
        {
            GuestPtr<CellGcmConfig> gcmConfigPtr = ppu.ReadArg<GuestPtr<CellGcmConfig>>(Arg0);

            // Copy the struct
            CellGcmConfig rsxConfig = _memoryManager.Read<CellGcmConfig>(_gcmConfigPtr);
            _memoryManager.Write(gcmConfigPtr, rsxConfig);

            return CellOk;
        }

        internal ulong CellGcmGetControlRegister(PpuThread ppu)
        {
            // Address goes to R3
            return _gcmCtrlPtr.Address;
        }

        internal ulong CellGcmAddressToOffset(PpuThread ppu)
        {
            uint address = ppu.ReadArg<uint>(Arg0);
            uint offsetPtr = ppu.ReadArg<uint>(Arg1);
            uint offset = _rsx.AddressToOffset(address);
            _memoryManager.Write<BigEndian<uint>>(offsetPtr, offset);

            return CellOk;
        }

        internal ulong CellGcmGetLabelAddress(PpuThread ppu)
        {
            uint index = ppu.ReadArg<uint>(Arg0);
            uint ret = _labelsPtr + (index * 0x10);

            return ret;
        }

        internal ulong CellGcmSetFlipMode(PpuThread ppu)
        {
            uint ret = ppu.ReadArg<uint>(Arg0);
            return ret; // No return ?
        }

        internal ulong CellGcmSetDisplayBuffer(PpuThread ppu)
        {
            byte bufferId = ppu.ReadArg<byte>(Arg0);
            uint offset = ppu.ReadArg<uint>(Arg1);
            uint pitch = ppu.ReadArg<uint>(Arg2);
            uint width = ppu.ReadArg<uint>(Arg3);
            uint height = ppu.ReadArg<uint>(Arg4);

            CellGcmDisplayBuffer displayBuffer = new()
            {
                Offset = offset,
                Pitch = pitch,
                Width = width,
                Height = height,
            };

            uint address = _displayBuffersPtr + (bufferId * _displayBufferSize);
            _memoryManager.Write(address, displayBuffer);

            Console.WriteLine($"[CellGcmSys] cellGcmSetDisplayBuffer bufferId = {bufferId} offset = 0x{offset:X} pitch = 0x{pitch:X} width = {width} height = {height}");
            return CellOk;
        }

        internal ulong CellGcmResetFlipStatus(PpuThread ppu)
        {
            _rsx.SetFlipStatus(GcmFlipStatus.Waiting);
            return CellOk;
        }

        internal ulong CellGcmGetFlipStatus(PpuThread ppu)
        {
            return _rsx.GetFlipStatus();
        }

        internal ulong CellGcmSetFlip(PpuThread ppu)
        {
            GuestPtr<CellGcmCtxData> ctxPtr = ppu.ReadArg<GuestPtr<CellGcmCtxData>>(Arg0); // Ctx argument
            byte bufferId = ppu.ReadArg<byte>(Arg1);

            CellGcmCtxData ctx = _memoryManager.Read<CellGcmCtxData>(ctxPtr);

            // Ensure enough space in the current command buffer
            if (ctx.Current + 8 >= ctx.End)
            {
                CellGcmCallback(ppu);
            }

            // Inject a flip command
            uint flipCommand = (int)NvCommand.GcmFlip | (1 << RsxCommand.RsxMethodCountShift); // 1 Argument
            _memoryManager.Write<BigEndian<uint>>(ctx.Current, flipCommand);
            _memoryManager.Write<BigEndian<uint>>(ctx.Current + 4, bufferId);
            ctx.Current += 8;

            _memoryManager.Write(ctxPtr, ctx);

            // Console.WriteLine($"[CellGcmSys] CellGcmSetFlip bufferId = {bufferId}");
            return CellOk;
        }

        internal ulong CellGcmSetWaitFlip(PpuThread ppu)
        {
            // TODO - how does it work?
            return CellOk;
        }

        internal ulong CellGcmGetTiledPitchSize(PpuThread ppu)
        {
            uint size = ppu.ReadArg<uint>(Arg0);
            int length = TiledPitchesTable.Length - 1;

            for (int i = 0; i < length; i++)
            {
                uint currentTilePitch = TiledPitchesTable[i];
                uint nextTilePitch = TiledPitchesTable[i + 1];

                if (size > currentTilePitch && size <= nextTilePitch)
                {
                    return nextTilePitch;
                }
            }

            return CellOk;
        }

        internal ulong CellGcmSetTileInfo(PpuThread ppu)
        {
            // TODO
            Console.WriteLine($"[CellGcmSys] cellGcmSetTileInfo");
            return CellOk;
        }

        internal ulong CellGcmBindTile(PpuThread ppu)
        {
            // TODO
            Console.WriteLine($"[CellGcmSys] cellGcmBindTile");
            return CellOk;
        }

        internal ulong CellGcmSetTile(PpuThread ppu)
        {
            // TODO
            Console.WriteLine($"[CellGcmSys] cellGcmSetTile");
            return CellOk;
        }

        internal ulong CellGcmBindZcull(PpuThread ppu)
        {
            // TODO
            Console.WriteLine($"[CellGcmSys] cellGcmBindZcull");
            return CellOk;
        }

        internal ulong CellGcmSetDebugOutputLevel(PpuThread ppu)
        {
            // TODO
            Console.WriteLine($"[CellGcmSys] CellGcmSetDebugOutputLevel");
            return CellOk;
        }

        internal ulong CellGcmMapMainMemory(PpuThread ppu)
        {
            GuestVoidPtr address = ppu.ReadArg<GuestVoidPtr>(Arg0);
            uint size = ppu.ReadArg<uint>(Arg1);
            GuestPtr<BigEndian<uint>> offsetPtr = ppu.ReadArg<GuestPtr<BigEndian<uint>>>(Arg2);

            Console.WriteLine($"[CellGcmSys] cellGcmMapMainMemory");

            // Find enough space of unmapped io and map ea to it
            uint pageCount = size >> CellGcmOffsetTable.PageShift;
            uint indexOffset = _offsetTable.FindUnmappedIOPages(_memoryManager, pageCount);

            for (uint i = 0; i < pageCount; i++)
            {
                uint io = (indexOffset + i) << CellGcmOffsetTable.PageShift;
                uint ea = address + (i << CellGcmOffsetTable.PageShift);
                _offsetTable.MapEAIO(_memoryManager, ea, io);
            }

            _memoryManager.Write<BigEndian<uint>>(offsetPtr, indexOffset << CellGcmOffsetTable.PageShift);
            return CellOk;
        }

        internal ulong CellGcmMapEAIOAddress(PpuThread ppu)
        {
            Console.WriteLine($"[{ppu.ThreadName}] [CellGcmSys] cellGcmMapEaIoAddress");

            uint eaStart = ppu.ReadArg<uint>(Arg0);
            uint ioStart = ppu.ReadArg<uint>(Arg1);
            uint size = ppu.ReadArg<uint>(Arg2);

            uint pageCount = size >> CellGcmOffsetTable.PageShift;

            for (uint i = 0; i < pageCount; i++)
            {
                uint page = i << CellGcmOffsetTable.PageShift;
                uint ea = eaStart + page;
                uint io = ioStart + page;
                _offsetTable.MapEAIO(_memoryManager, ea, io);
            }

            return CellOk;
        }

        internal ulong CellGcmMapEaIoAddressWithFlags(PpuThread ppu)
        {
            // We ignore flags for now
            Console.WriteLine($"[{ppu.ThreadName}] [CellGcmSys] CellGcmMapEaIoAddressWithFlags . CellGcmMapEaIoAddress");
            return CellGcmMapEAIOAddress(ppu);
        }

        internal ulong CellGcmGetOffsetTable(PpuThread ppu)
        {
            GuestPtr<CellGcmOffsetTable> offsetTablePtr = ppu.ReadArg<GuestPtr<CellGcmOffsetTable>>(Arg0);
            Console.WriteLine($"[{ppu.ThreadName}] [CellGcmSys] cellGcmGetOffsetTable");

            // Copy our internal offset table
            _memoryManager.Write(offsetTablePtr, _offsetTable);
            return CellOk;
        }

        internal ulong CellGcmGetReportDataAddressLocation(PpuThread ppu)
        {
            uint index = ppu.ReadArg<uint>(Arg0);
            uint location = ppu.ReadArg<uint>(Arg1);

            if (index >= 2048)
            {
                throw new IndexOutOfRangeException($"[CellGcmSys] report index is out of range: {index}");
            }

            if (location == 1)
            {
                return _offsetTable.IOToEA(_memoryManager, 0x0E000000 + (index * 16));
            }
            else
            {
                return _reportsPtr + (index * 16);
            }
        }

        internal ulong CellGcmGetReportDataLocation(PpuThread ppu)
        {
            return CellGcmGetReportDataAddressLocation(ppu);
        }

        internal ulong CellGcmSetSecondVFrequency(PpuThread ppu)
        {
            // TODO
            return CellOk;
        }

        internal ulong CellGcmSetVBlankFrequency(PpuThread ppu)
        {
            // TODO
            uint freq = ppu.ReadArg<uint>(Arg0);
            return CellOk;
        }

        internal ulong CellGcmSetVBlankHandler(PpuThread ppu)
        { 
            _rsx.VblankHandler = ppu.ReadArg<GuestVoidPtr>(Arg0);
            return CellOk;
        }

        internal ulong CellGcmSetFlipHandler(PpuThread ppu)
        { 
            _rsx.FlipHandler = ppu.ReadArg<GuestVoidPtr>(Arg0);
            return CellOk;
        }

        internal ulong CellGcmGetLastFlipTime(PpuThread ppu)
        {
            return _rsx.LastFlipTime;
        }

        internal ulong CellGcmGetLastSecondVTime(PpuThread ppu)
        {
            // TODO
            return CellOk;
        }

        internal ulong CellGcmGetDefaultCommandWordSize(PpuThread ppu)
        {
            return DefaultCommandWordSize;
        }

        internal ulong CellGcmGetDefaultSegmentWordSize(PpuThread ppu)
        {
            return DefaultSegmentWordSize;
        }

        internal ulong CellGcmSetPrepareFlip(PpuThread ppu)
        {
            return CellGcmSetFlip(ppu);
        }

        internal ulong CellGcmSetFlipCommandWithWaitLabel(PpuThread ppu)
        {
            return CellGcmSetFlip(ppu);
        }

        private void AllocateGcmMemory(PpuThread ppu)
        {
            // Allocate Gcm types
            uint alignment = 16;

            // Allocate config and context
            _gcmConfigPtr = _memoryManager.Allocator.AllocateHeapMemory(_configSize, alignment).VirtualAddress;
            _gcmCtxPtr = _memoryManager.Allocator.AllocateHeapMemory(_ctxSize, alignment).VirtualAddress;

            // Allocate ctrl and labels
            _gcmCtrlPtr = _memoryManager.Allocator.AllocateHeapMemory(_ctrlSize, alignment).VirtualAddress;
            _labelsPtr = _memoryManager.Allocator.AllocateHeapMemory(LabelsSize, alignment).VirtualAddress;

            // Allocate display buffer array
            _displayBuffersPtr = _memoryManager.Allocator.AllocateHeapMemory(_displayBufferArraySize, alignment).VirtualAddress;

            // Allocate local reports area
            _reportsPtr = _memoryManager.Allocator.AllocateHeapMemory(ReportAreaSize, alignment).VirtualAddress;
        }

        private void InitOffsetTable(in CellGcmConfig config)
        {
            // Allocate table memory
            MemoryManager.MemoryBlock block = _memoryManager.Allocator.AllocateHeapMemory(CellGcmOffsetTable.TableByteSize);
            _memoryManager.ClearVirtualMemory(block.VirtualAddress, (int)block.Size, 0xFF); // The table is initialized to all 0xFF

            _offsetTable = new()
            {
                IOTableAddress = block.VirtualAddress,
                EATableAddress = block.VirtualAddress + (CellGcmOffsetTable.IOEntriesCount * CellGcmOffsetTable.EntrySize)
            };

            // Initial mapping of all IO pages to low EA pages
            uint ioBase = config.IOAddress;
            uint eaBase = 0;
            uint pageCount = config.IOMemorySize >> CellGcmOffsetTable.PageShift;

            for (uint page = 0; page < pageCount; page++)
            {
                uint io = ioBase + (page << CellGcmOffsetTable.PageShift);
                uint eaa = eaBase + (page << CellGcmOffsetTable.PageShift);

                _offsetTable.MapEAIO(_memoryManager, io, eaa);
            }

            // Copy offset table to Rsx
            _rsx.OffsetTable = _offsetTable;
        }
    }
}
