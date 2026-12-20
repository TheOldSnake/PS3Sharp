using PS3Sharp.Cell.Ppu;
using PS3Sharp.Cell.Rsx.ShaderGenerators.FragmentShader;
using PS3Sharp.Cell.Rsx.ShaderGenerators.VertexShader;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.Renderers;
using System.Buffers.Binary;
using static PS3Sharp.Cell.Rsx.RsxConstants;
using static PS3Sharp.OS.Modules.CellGcmSys;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer : IEmulatorThread
    {
        internal readonly struct RsxFrameBuffer
        {
            internal readonly uint Address { get; init; }
            internal readonly uint Pitch { get; init; }
            internal readonly uint Width { get; init; }
            internal readonly uint Height { get; init; }
        }

        internal enum RsxThreadStates
        {
            Running,
            Paused,
            Stopped
        }

        // Constants
        internal const uint VramSize = 249 * 1024 * 1024;   // 249MB
        internal const ulong FrameTimeUs = (ulong)(16.666 * 1000);

        private PpuThread? PpuCallbackThread;           // Thread for executing Rsx callbacks that are Ppu functions
        private readonly ThreadManager _threadManager;
        private readonly MemoryManager _memoryManager;
        private readonly EmulatorWindow _window;
        private readonly VertexShaderGenerator _vertexShaderGenerator;
        private readonly FragmentShaderGenerator _fragmentShaderGenerator;
        private readonly Stack<uint> _callStack = new();
        private readonly RsxFrameBuffer[] _frameBuffers = new RsxFrameBuffer[255];
        private GuestVoidPtr _vramPtr;

        // Gcm
        private GuestPtr<CellGcmConfig> _configPtr;
        private GuestPtr<CellGcmCtxData> _ctxPtr;
        private GuestPtr<CellGcmCtrl> _ctrlPtr;
        private GuestPtr<BigEndian<ulong>> _labelsPtr;
        internal CellGcmOffsetTable OffsetTable { get; set; }
        internal ManualResetEventSlim CommandBufferCompletedEvent { get; } = new(false);

        private ulong _flipStatus;
        private ulong _lastVblank;

        private IEmulatorRenderer Renderer => _window.Renderer!;
        private bool ShouldExit => _threadManager.GlobalCancellationSource.IsCancellationRequested || LocalCancellationToken.IsCancellationRequested;

        internal Lock RsxLock { get; } = new();
        internal CancellationTokenSource LocalCancellationToken { get; } = new();
        internal RsxState CurrentState { get; }
        internal bool IsInitialized { get; private set; }

        // Ppu event handlers
        internal GuestVoidPtr VblankHandler { get; set; }
        internal GuestVoidPtr FlipHandler { get; set; }
        internal ulong LastFlipTime;

        internal RsxThreadStates RsxThreadState { get; private set; } = RsxThreadStates.Stopped;
        internal Thread NativeThread { get; }
        internal int ExitCode { get; private set; }

        internal RealitySynthesizer(ThreadManager threadManager, MemoryManager memoryManager, EmulatorWindow window)
        {
            _threadManager = threadManager;
            _memoryManager = memoryManager;
            _window = window;

            CurrentState = new RsxState(_memoryManager, this);
            _vertexShaderGenerator = new();
            _fragmentShaderGenerator = new(_memoryManager);

            // Create a native thread
            NativeThread = new Thread(RunRsx)
            {
                Name = "RSX Native Thread"
            };
        }

        internal GuestVoidPtr InitializeRsx(PpuThread ppu, GuestPtr<CellGcmConfig> configPtr, GuestPtr<CellGcmCtrl> ctrlPtr, GuestPtr<CellGcmCtxData> ctxPtr, GuestPtr<BigEndian<ulong>> labelsPointer)
        {
            if (IsInitialized)
            {
                throw new Exception($"RSX is already initialized");
            }

            _configPtr = configPtr;
            _ctrlPtr = ctrlPtr;
            _ctxPtr = ctxPtr;
            _labelsPtr = labelsPointer;

            // Allocate vram
            MemoryManager.MemoryBlock vram = _memoryManager.Allocator.AllocateVirtualAddress(MemoryConstants.RsxVideoMemStart, VramSize);
            _vramPtr = vram.VirtualAddress;

            // Create callback ppu thread
            ulong toc = ppu.ReadArg<ulong>(2);
            PpuCallbackThread = _threadManager.CreatePPUThread("RsxPpuThread", 0, 0, 0, ppu.SyscallDispatcher);
            PpuCallbackThread.WriteReg(2, toc);

            IsInitialized = true;

            Console.WriteLine($"RSX Config at 0x{_configPtr:X8}");
            Console.WriteLine($"RSX Ctr at 0x{_ctrlPtr:X8}");
            Console.WriteLine($"RSX Ctx at 0x{_ctxPtr:X8}");
            Console.WriteLine($"RSX Labels at 0x{_labelsPtr:X8}");
            Console.WriteLine($"RSX Vram at 0x{_vramPtr:X8}");

            return _vramPtr;
        }

        internal uint AddressToOffset(uint address)
        {
            // Relative to Vram
            if (address >= _vramPtr.Address)
            { 
                return address - _vramPtr.Address;
            }

            // Relative to mapped memory
            return OffsetTable.EAToIO(_memoryManager, address);
        }

        internal uint OffsetToAddress(uint offset, GcmLocation location)
        {
            switch (location)
            {
                // Relative to Rsx VRAM
                case GcmLocation.GcmLocationRsx:
                    CellGcmConfig config = _memoryManager.Read<CellGcmConfig>(_configPtr);
                    return offset + config.LocalAddress;

                // Relative to mapped memory
                case GcmLocation.GcmLocationCell:
                    return OffsetTable.IOToEA(_memoryManager, offset);

                case GcmLocation.GcmLocationReport: // TODO
                default:
                    throw new Exception($"TODO: Location = {location}");
            }
        }

        internal void RsxThreadMain()
        {
            // This lock synchronizes with CellGcm code,
            // but not arbitrary ppu memory writes, hence the volatile use
            using (RsxLock.EnterScope())
            {
                unsafe
                {
                    // Note: we control and guarantee the alignment of this struct
                    CellGcmCtrl* ctrl = _memoryManager.GetPtr(_ctrlPtr);

                    // Big endian read
                    uint put = Volatile.Read(ref DangerousPutBERef(ctrl));
                    uint get = Volatile.Read(ref DangerousGetBERef(ctrl));

                    if (put != get)
                    {
                        CommandBufferCompletedEvent.Reset();
                        RunCommandBuffer(ctrl);
                        CommandBufferCompletedEvent.Set();
                    }
                }
            }

            // vblank every 1000 µs
            ulong current_us = Utility.ReadTime_Microseconds();
            if (current_us - _lastVblank >= 1000)
            {
                Vblank();
                _lastVblank = current_us;

                // Also Process window events
                _window.ProcessEvents();
            }

            Thread.Yield();
        }

        internal unsafe void RunCommandBuffer(CellGcmCtrl* ctrl)
        {
            // PUT is acquire-read: hopefully this ensures that
            // the command-buffer reads below observe the PPU's
            // stores that preceded its PUT store (x86-64 TSO provides the PPU-side order;
            // this acquire provides the RSX-side).

            // Ideally we would want PPU side to use Volatile.Write as well for these addresses
            // but currently, we rely on the guest executing one of the sync instructions or a sleep syscall
            // which are sync points that use Interlocked.MemoryBarrier()

            unsafe
            {
                ref uint putBe = ref DangerousPutBERef(ctrl);
                ref uint getBe = ref DangerousGetBERef(ctrl);
                uint put = BinaryPrimitives.ReverseEndianness(Volatile.Read(ref putBe));
                uint get = BinaryPrimitives.ReverseEndianness(Volatile.Read(ref getBe));

                while (put != get)
                {
                    uint currentAddress = OffsetTable.IOToEA(_memoryManager, get);
                    get += 4;

                    RsxCommand command = new()
                    {
                        Raw = _memoryManager.Read<BigEndian<int>>(currentAddress)
                    };

                    if (command.IsFlowControl)
                    {
                        get = HandleFlowControl(command, get);
                        continue;
                    }

                    uint parameterAddress = OffsetTable.IOToEA(_memoryManager, get);
                    get += HandleInstruction(command, parameterAddress);

                    // Release GET: publish this command's effects so the PPU can observe the new GET.
                    Volatile.Write(ref getBe, BinaryPrimitives.ReverseEndianness(get));
                }
            }
        }

        internal uint HandleFlowControl(RsxCommand command, uint get)
        {
            unsafe
            {
                // Jump
                if (command.IsJump)
                {
                    return command.JumpOffset;
                }

                // Call
                if (command.IsCall)
                {
                    _callStack.Push(get);
                    return command.CallOffset;
                }

                // Return
                if (command.IsReturn)
                {
                    return _callStack.Pop();   
                }

                throw new InvalidOperationException($"No control flow flag was set");
            }
        }

        internal bool RsxTryFlush(uint ctxAddress)
        {
            using (RsxLock.EnterScope())
            {
                unsafe
                {
                    CellGcmCtrl* ctrl = _memoryManager.GetPtr(_ctrlPtr);

                    if (ctrl->Put != ctrl->Get)
                    {
                        ctrl->Put = AddressToOffset(ctxAddress);
                        CommandBufferCompletedEvent.Reset();
                        return true;
                    }
                }
            }

            // We return false if there is nothing to flush (Get == Put) to avoid a deadlock,
            // However, I am not sure if this is supposed to happen to begin with ...
            return false;
        }

        internal void SetFrameBuffer(int id, uint offset, uint pitch, uint width, uint height)
        {
            // TODO: Handle more than 2 framebuffers ...
            if (id > 1)
            {
                throw new Exception($"[CellGcmSys] Set Display Buffer: {id}");
            }

            using (RsxLock.EnterScope())
            {
                _frameBuffers[id] = new()
                {
                    Address = _vramPtr.Address + offset,
                    Pitch = pitch,
                    Width = width,
                    Height = height,
                };
            }
        }

        internal void SetFlipStatus(GcmFlipStatus status)
        {
            using (RsxLock.EnterScope())
            {
                _flipStatus = (ulong)status;
            }
        }

        internal ulong GetFlipStatus()
        {
            using (RsxLock.EnterScope())
            {
                return _flipStatus;
            }
        }

        internal void PrintCommand(RsxCommand command)
        {
            Console.WriteLine($"RSX Command = 0x{command.Raw:X8} - " +
                $"NonIncrement = {command.NonIncrement} - " +
                $"Jump = {command.IsJump} - " +
                $"Return = {command.IsReturn} - " +
                $"Call = {command.IsReturn} - " +
                $"MethodCount: 0x{command.MethodCount:X} - " +
                $"MethodRegister = 0x{command.MethodRegister:X} - " +
                $"MethodSubChannel = 0x{command.MethodSubChannel:X} - " +
                $"JumpOffset = 0x{command.JumpOffset:X} - " +
                $"CallOffset = 0x{command.CallOffset:X}");
        }

        public void StartThread()
        {
            //Console.WriteLine($"RSX Thread Started");
            RsxThreadState = RsxThreadStates.Running;
            NativeThread.Start();
        }

        public void PauseThread()
        {
            //Console.WriteLine($"RSX Thread Paused");
            RsxThreadState = RsxThreadStates.Paused;
        }

        public void StopThread()
        {
            //Console.WriteLine($"RSX Thread Stopped");
            RsxThreadState = RsxThreadStates.Stopped;
        }

        internal bool AddressIsSurface(uint address)
        {
            return Renderer.AddressIsSurface(address);
        }

        private unsafe ref uint DangerousPutBERef(CellGcmCtrl* ctrl)
        {
            return ref BigEndian<uint>.GetBERef(ref ctrl->Put);
        }

        private unsafe ref uint DangerousGetBERef(CellGcmCtrl* ctrl)
        {
            return ref BigEndian<uint>.GetBERef(ref ctrl->Get);
        }

        private void RunRsx()
        {
            // Create a window and GL renderer
            if (!_window.IsWindowCreated)
            {
                _window.CreateWindow();
            }

            try
            {
                while (!ShouldExit)
                {
                    RsxThreadMain();
                }
            }
            catch (Exception exception)
            {
                string msg = GetException(exception);
                Console.WriteLine(msg);
                ExitCode = 1;
                _threadManager.RequestShutdown();
            }
            finally
            {
                // The RSX thread is responsible of disposing the window and GL renderer
                _window.Dispose();
            }
        }

        private static string GetException(Exception exception)
        {
            string exceptionMessage = exception.Message;
            string? trace = exception.StackTrace;
            string msg = $"RSX Exception: {exceptionMessage} Trace: {trace}";
            return msg;
        }
    }
}
