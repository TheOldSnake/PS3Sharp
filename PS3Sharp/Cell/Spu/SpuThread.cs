using PS3Sharp.Cell.Spu.Interpreter;
using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using PS3Sharp.HostMemory;
using PS3Sharp.OS.Lv2;
using PS3Sharp.OS.Syscall;
using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using static PS3Sharp.Cell.ErrorCode;

namespace PS3Sharp.Cell.Spu
{
    internal sealed unsafe class SpuThread : IDisposable
    {
        // Unmanaged state
        [StructLayout(LayoutKind.Sequential)]
        internal struct SpuState
        {
            internal uint PC;
            internal SpuRegisterArray GPR;
        }

        [StructLayout(LayoutKind.Sequential)]
        internal struct MfcListEntry : IPS3Struct
        {
            internal byte Sb;                // Stall-and-notify bit
            internal byte Pad;
            internal BigEndian<ushort> Size; // Transfer size
            internal BigEndian<uint> Ea;     // Destination/source in main memory
        }

        internal enum ThreadStatus
        {
            Stopped = 0,
            Running = 1,
        }

        // MFC channels map
        internal enum MfcChannel
        {
            RdEventStat = 0x0,      // Read Event Stat
            WrEventMask = 0x1,      // Write Event Mask
            WrEventAck  = 0x2,      // Write Event Acknowledgment
            WrDec = 0x7,            // Write Decrementer
            RdDec = 0x8,            // Read Decrementer
            RdEventMask  = 0xB,     // Read Event Mask
            RdTagMask = 0xC,        // Read Tag-Group Query Mask
            RdMachStat = 0xD,       // Read Machine Status
            Lsa = 0x10,             // Local Storage Address
            Eah = 0x11,             // Effective Address High
            Eal = 0x12,             // Effective Address Low or List Address
            Size = 0x13,            // Transfer Size
            TagId = 0x14,           // Tag Identification
            Cmd = 0x15,             // Opcode
            WrTagMask = 0x16,       // Write Tag-Group Query Mask
            WrTagUpdate = 0x17,     // Write Tag Status Update Request
            RdTagStat = 0x18,       // Read Tag-Group Status
            RdAtomicStat = 0x1B,    // Read Atomic Command Status
            WrOutMbox = 0x1C,       // Write Outbound Mailbox
            RdInMbox = 0x1D,        // Read Inbound Mailbox
            WrOutIntrMbox = 0x1E,   // Write Outbound Interrupt Mailbox
        }

        internal enum MfcCommand
        {
            Put = 0x20,
            Putf = 0x22,
            Putl = 0x24,
            Putlb = 0x25,
            Putlf = 0x26,
            Get = 0x40,
            Getb = 0x41,
            Getf = 0x42,
            Getl = 0x44,
            Getlb = 0x45,
            Getlf = 0x46,
            Putlluc = 0xB0,
            Putllc = 0xB4,
            Getllar = 0xD0,
        }

        // Atomic stat bits for Put/Get lock-line commands
        internal enum AtomicStat : uint
        {
            PutllcSucceeded = 0,
            PutllcFailed = 1,
            PutllucCompleted = 1 << 1,
            GetllarCompleted = 1 << 2,
        }

        internal enum EventStat : uint
        {
            Tg = 1 << 0,    // MFC tag-group status update event
            Sn = 1 << 1,    // MFC list command stall-and-notify event 
            Qv = 1 << 3,    // MFC SPU command queue available event
            Mb = 1 << 4,    // SPU inbound mailbox available event
            Tm = 1 << 5,    // SPU decrementer event
            Me = 1 << 6,    // SPU outbound interrupt mailbox available event
            Le = 1 << 7,    // SPU outbound mailbox available event 
            S2 = 1 << 8,    // SPU signal notification 2 available event 
            S1 = 1 << 9,    // SPU signal notification 1 available event 
            Lr = 1 << 10,   // Lock line reservation lost event
            A = 1 << 11,    // Privileged attention event
            Ms = 1 << 12,   // Multisource synchronization event 
        }

        // Size of local storage
        internal const int LocalStorageSize = 256 * 1024;
        internal const int LocalStorageMask = LocalStorageSize - 1;

        // Size of SPU cache line in bytes
        internal const int CacheLineSize = 128;
        internal const uint GlobalCacheLineMask = 0xFFFFFF80;
        internal const uint LocalCacheLineMask = GlobalCacheLineMask & LocalStorageMask;

        // Total ports
        internal const int PortCount = 64;

        // Empty port value
        internal const uint FreePort = 0xFFFFFFFF;

        // Port mappings
        private readonly Lv2EventQueue?[] _ports = new Lv2EventQueue?[PortCount];

        // internal MFC channels
        private uint _eventMask;
        private uint _lsa;                
        private uint _eah;               
        private uint _eal;                
        private uint _transferSize;       
        private uint _tagId;              
        private uint _tagMask;           
        private AtomicStat _atomicStat;   

        private uint _eventStat;
        private uint _lastReservedAddress;
        private readonly ManualResetEventSlim _lostReservationEvent = new(false);

        private readonly BlockingCollection<uint> _outMBox = new(boundedCapacity: 4);
        private readonly BlockingCollection<uint> _inMBox = new(boundedCapacity: 4);
        private uint _inMboxCount;

        private int _decrementer = 0;
        private bool _decrementerEnabled = false; // temporary

        private readonly Lv2SpuThreadGroup? _ownerGroup;
        private readonly SysEventFlag _sysEventFlag;

        // Allocate native state and local storage
        private readonly NativeMemoryHandle<SpuState> _stateHandle = new((nuint)sizeof(SpuState));
        private readonly NativeMemoryHandle<byte> _lsHandle = new(LocalStorageSize);

        internal Task? CurrentTask { get; private set; }
        internal string ThreadName { get; }
        internal uint ID { get; }
        internal uint GroupID { get; }
        internal SysSpu.SysSpuImage Image { get; }
        internal SysSpu.SysSpuThreadArgument Argument { get; }
        internal Lock SpuLock { get; } = new();
        internal CancellationTokenSource LocalCts { get; } = new();
        internal bool ShouldExit => LocalCts.IsCancellationRequested || (_ownerGroup != null && _ownerGroup.GroupCts.IsCancellationRequested);

        internal ThreadStatus Status { get; private set; } = ThreadStatus.Stopped;
        internal MemoryManager MemoryManager { get; }

        /// <summary>
        /// Gets a pointer to the native SPU state.
        /// </summary>
        /// <remarks>
        /// The native SpuState allocation remains valid for the lifetime
        /// of the private NativeMemoryHandle, which remains valid for the lifetime of the SpuThread.
        /// </remarks>
        internal SpuState* State => _stateHandle.NativePointer;

        /// <summary>
        /// Gets a pointer to the native SPU local storage.
        /// </summary>
        /// <remarks>
        /// The native local storage allocation remains valid for the lifetime
        /// of the private NativeMemoryHandle, which remains valid for the lifetime of the SpuThread.
        /// </remarks>
        internal byte* LsPtr => _lsHandle.NativePointer;

        internal SpuThread(string name, uint id, uint groupID, SysSpu.SysSpuImage img, SysSpu.SysSpuThreadArgument arg, MemoryManager memoryManager, Lv2SpuThreadGroup ownerGroup, SysEventFlag sysEventFlag)
        {
            MemoryManager = memoryManager;
            ThreadName = name;
            ID = id;
            GroupID = groupID;
            Image = img;
            Argument = arg;
            _ownerGroup = ownerGroup;
            _sysEventFlag = sysEventFlag;
            MemoryManager.RegisterReservationKey(ID);
        }

        internal SpuThread(string name, uint id, MemoryManager memoryManager, SysEventFlag sysEventFlag)
        {
            MemoryManager = memoryManager;
            ThreadName = name;
            ID = id;
            _sysEventFlag = sysEventFlag;
            MemoryManager.RegisterReservationKey(ID);
        }

        internal bool PortIsFree(int port) => _ports[port] == null;

        internal void SetPort(int port, Lv2EventQueue equeue)
        {            
            if (!PortIsFree(port))
            {
                throw new Exception($"[Spu] Port is not free");
            }

            _ports[port] = equeue;
        }

        internal void Start()
        {
            unsafe
            {
                // SAFETY: The native SpuState memory remains valid for the lifetime of the SpuThread.
                *State = default;
                _lostReservationEvent.Reset();

                // Default stack pointer
                State->GPR[1].UInts[3] = 0x3FFF0;

                // Load image to local storage
                LoadImage();

                // Set args
                State->GPR[3].ULongs[1] = Argument.Arg1;
                State->GPR[4].ULongs[1] = Argument.Arg2;
                State->GPR[5].ULongs[1] = Argument.Arg3;
                State->GPR[6].ULongs[1] = Argument.Arg4;

                State->PC = Image.Entry;
            }

            Status = ThreadStatus.Running;
            CurrentTask = Task.Run(RunSpu);
        }

        internal void LoadImage()
        {
            if (Image.Entry == 0)
            {
                throw new Exception($"[Spu] Image null pointer");
            }

            BigEndianGuestPtr<SysSpu.SysSpuSegment> segmentsPtr = Image.SegmentsPtr;
            uint count = (uint)Image.SegmentsCount;

            ReadOnlySpan<SysSpu.SysSpuSegment> segments = MemoryManager.ReadArray<SysSpu.SysSpuSegment>(segmentsPtr, (int)count);

            for (int i = 0; i < segments.Length; i++)
            {
                LoadSegment(segments[i]);
            }
        }

        private void LoadSegment(SysSpu.SysSpuSegment segment)
        {
            int size = segment.Size;
            uint src = segment.Src;
            uint ls = segment.LSAddress;

            //Console.WriteLine($"[Spu] Loading Spu segment at 0x{src:X8} to local address 0x{ls:X8} type = {segment.Type}");

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                // Copy from src to SPU local storage buffer
                Span<byte> dest = new(LsPtr + ls, size);

                switch (segment.Type)
                {
                    case SysSpu.SysSpuSegmentTypeCopy:
                        MemoryManager.CopyBufferFromVirtualMemory(src, dest);
                        break;

                    case SysSpu.SysSpuSegmentTypeFill:
                        dest.Fill((byte)src);
                        break;
                }
            }
        }

        internal void RunSpu()
        {
            // TODO: Add shutdown path / cancellation source through thread manager

            try
            {
                while (!ShouldExit)
                {
                    SpuInterpreter.Step(this);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                Console.WriteLine($"Full trace:\n {ex.StackTrace}");
                Environment.Exit(1);
            }
        }

        /// <summary>
        /// Reads a value of type <typeparamref name="T"/> from native local storage.
        /// </summary>
        /// <remarks>
        /// The offset and size of <typeparamref name="T"/> must remain within the native local storage boundaries.
        /// </remarks>
        internal T ReadStorage<T>(uint offset) where T : unmanaged 
        {
            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                return Unsafe.ReadUnaligned<T>(LsPtr + offset);
            }
        }

        /// <summary>
        /// Writes a value of type <typeparamref name="T"/> to native local storage.
        /// </summary>
        /// <remarks>
        /// The offset and size of <typeparamref name="T"/> must remain within the native local storage boundaries.
        /// </remarks>
        internal void WriteStorage<T>(uint offset, T value) where T : unmanaged 
        {
            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Unsafe.WriteUnaligned(LsPtr + offset, value);
            }
        }

        internal SpuInstruction ReadInstruction()
        {
            unsafe
            {
                SpuInstruction instruction = new()
                {
                    Raw = ReadStorage<BigEndian<int>>(State->PC),
                };

                State->PC += 4;
                return instruction;
            }
        }

        internal uint ReadChannel(int channelNumber)
        {
            MfcChannel channel = (MfcChannel)channelNumber;
           // Console.WriteLine($"ReadChannel {channel} pc = 0x{State->PC:X}");

            switch (channel)
            {
                case MfcChannel.RdEventStat:
                    return ReadEventStat();

                case MfcChannel.RdDec:
                    return (uint)_decrementer;

                case MfcChannel.RdEventMask:
                    return _eventMask;

                case MfcChannel.RdTagMask:
                    return _tagMask;

                // Stub
                case MfcChannel.RdMachStat:
                    return 0;

                // Stub
                case MfcChannel.RdTagStat:
                    return _tagMask;

                case MfcChannel.RdAtomicStat:
                    return (uint)_atomicStat;

                case MfcChannel.RdInMbox: // Blocking
                    return ReadInMbox();

                default:
                    uint pc = State->PC - 4;
                    throw new Exception($"[Spu] Unhandled read from channel: 0x{channelNumber:X} at: 0x{pc:X}");
            }
        }

        internal uint ReadChannelCount(int channelNumber)
        {
            MfcChannel channel = (MfcChannel)channelNumber;
           // Console.WriteLine($"ReadChannelCount {channel} pc = 0x{State->PC:X}");

            switch (channel)
            {
                // Stub
                case MfcChannel.WrTagUpdate:
                    return 1;

                // Not sure how this works but the manual says "It returns 1 if the status is available"
                case MfcChannel.RdTagStat:
                    return 1;

                case MfcChannel.RdInMbox:
                    return Volatile.Read(ref _inMboxCount);

                // Stub: Always report that there is an available slot in the mailbox
                case MfcChannel.WrOutIntrMbox:
                    return 1;

                default:
                    uint pc = State->PC - 4;
                    throw new Exception($"[Spu] Unhandled read channel count from channel: 0x{channelNumber:X} at: 0x{pc:X}");
            }
        }

        internal void WriteChannel(int channelNumber, uint value)
        {
            MfcChannel channel = (MfcChannel)channelNumber;
           // Console.WriteLine($"WriteChannel {channel} pc = 0x{State->PC:X}");

            switch (channel)
            {
                case MfcChannel.WrEventMask:
                    _eventMask = value;
                    break;

                case MfcChannel.WrEventAck:
                    AcknowledgeEventStat(value);
                    break;

                case MfcChannel.WrDec:
                    _decrementer = (int)value;
                    _decrementerEnabled = true;
                    break;

                case MfcChannel.Lsa:
                    _lsa = value;
                    break;

                case MfcChannel.Eah:
                    _eah = value;
                    break;

                case MfcChannel.Eal:
                    _eal = value;
                    break;

                case MfcChannel.Size:
                    _transferSize = value;
                    break;

                case MfcChannel.TagId:
                    _tagId = value;
                    break;

                case MfcChannel.Cmd:
                    ExecuteCommand(value);
                    break;

                case MfcChannel.WrTagMask:
                    _tagMask = value;
                    break;

                case MfcChannel.WrTagUpdate:
                    //Console.WriteLine($"[Spu] TODO WrTagUpdate");
                    break;

                case MfcChannel.WrOutMbox: // Blocking
                    _outMBox.Add(value);
                    break;

                case MfcChannel.WrOutIntrMbox:
                    WriteOutIntrMbox(value);
                    break;

                default:
                    uint pc = State->PC - 4;
                    throw new Exception($"[Spu] Unhandled write to channel: 0x{channelNumber:X} at: 0x{pc:X}");
            }
        }

        private void ExecuteCommand(uint commandNumber)
        {
            Console.WriteLine($"! SPU: spu id = 0x{ID:x} pc = 0x{(State->PC-4):x} - mfc cmd: 0x{commandNumber:x} size: 0x{_transferSize:x} eah: 0x{_eah:x} eal: 0x{_eal:x} lsa: 0x{_lsa:x}");
            MfcCommand command = (MfcCommand)commandNumber;
            switch (command)
            {
                case MfcCommand.Put:
                case MfcCommand.Putf:
                    Put();
                    break;

                case MfcCommand.Putl:
                case MfcCommand.Putlb:
                case MfcCommand.Putlf:
                    Putl();
                    break;

                case MfcCommand.Get:
                case MfcCommand.Getb:
                case MfcCommand.Getf:
                    Get();
                    break;

                case MfcCommand.Getl:
                case MfcCommand.Getlb:
                case MfcCommand.Getlf:
                    Getl();
                    break;

                case MfcCommand.Putllc:
                    Putllc();
                    break;

                case MfcCommand.Putlluc:
                    Putlluc();
                    break;

                case MfcCommand.Getllar:
                    Getllar();
                    break;

                default:
                    uint pc = State->PC - 4;
                    throw new Exception($"[Spu] Unhandled MFC Command: 0x{commandNumber:X} at: 0x{pc:X}");
            }
        }

        internal void WriteInMbox(uint value)
        {
            _inMBox.Add(value);

            if (Interlocked.Increment(ref _inMboxCount) == 1)
            {
                SetEventStat(EventStat.Mb);
            }
        }

        internal uint ReadInMbox()
        {
            uint value = _inMBox.Take();

            if (Interlocked.Decrement(ref _inMboxCount) == 0)
            {
               ClearEventStat(EventStat.Mb);
            }

            return value;
        }

        /// <summary>
        /// Gets a span over the native local storage memory.
        /// </summary>
        /// <remarks>
        /// The sum of <paramref name="lsa"/> and <paramref name="size"/> must not exceed
        /// the native local storage boundaries.
        /// </remarks>
        private unsafe Span<byte> GetStorageSpan(uint lsa, int size)
        {
            byte* nativeAddress = LsPtr + lsa;
            return new(nativeAddress, size);
        }

        private void Put()
        {
            // transfers the number of bytes specified by the transfer size parameter from the 
            // local storage address of the SPU to the effective address.
            int size = (int)_transferSize;

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Span<byte> src = GetStorageSpan(_lsa, size);
                MemoryManager.CopyBufferToVirtualMemory(src, _eal);
            }

           // Console.WriteLine($"[Spu: 0x{ID:X8}] MFC Put: ls = 0x{_lsa:X}, eal = 0x{_eal:X}, size = 0x{_transferSize:X} pc = 0x{State->PC:X}");
        }

        private void Get()
        {
            // Transfers the number of bytes specified by the transfer size parameter from the
            // effective address to the local storage address of the SPU
            int size = (int)_transferSize;

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Span<byte> dst = GetStorageSpan(_lsa, size);
                MemoryManager.CopyBufferFromVirtualMemory(_eal, dst);
            }

           // Console.WriteLine($"[Spu: 0x{ID:X8}] MFC Get: ls = 0x{_lsa:X}, eal = 0x{_eal:X}, size = 0x{_transferSize:X} pc = 0x{State->PC:X}");
        }

        private void Putllc()
        {
            // Puts lock line conditional on a reservation
            uint srcAddress = _lsa & LocalCacheLineMask;
            uint destAddress = _eal & GlobalCacheLineMask;
            bool success;

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Span<byte> src = GetStorageSpan(srcAddress, CacheLineSize);
                success = MemoryManager.StoreConditional(destAddress, ID, src);
                _atomicStat = success ? AtomicStat.PutllcSucceeded : AtomicStat.PutllcFailed;
            }

            _lostReservationEvent.Reset();
            _lastReservedAddress = 0;

           // Console.WriteLine($"[Spu: 0x{ID:X8}] MFC Putllc: ls = 0x{_lsa:X}, eal = 0x{_eal:X} success: {success} pc = 0x{State->PC:X}");
        }

        private void Putlluc()
        {
            // Put lock line unconditional
            uint srcAddress = _lsa & LocalCacheLineMask;
            uint destAddress = _eal & GlobalCacheLineMask;

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Span<byte> src = GetStorageSpan(srcAddress, CacheLineSize);
                MemoryManager.CopyBufferToVirtualMemory(src, destAddress);
                _atomicStat = AtomicStat.PutllucCompleted;
            }

            // Set LR if the address is a reserved address
            if (srcAddress == _lastReservedAddress)
            {
                SetEventStat(EventStat.Lr);
                MemoryManager.InvalidateReservations(_lastReservedAddress, CacheLineSize);
                _lostReservationEvent.Reset();
                _lastReservedAddress = 0;
            }

            // Console.WriteLine($"[Spu: 0x{ID:X8}] MFC Putlluc: ls = 0x{_lsa:X}, eal = 0x{_eal:X} pc = 0x{State->PC:X}");
        }

        private void Getllar()
        {
            // Gets a lock line and creates a reservation
            uint srcAddress = _eal & GlobalCacheLineMask;
            uint destAddress = _lsa & LocalCacheLineMask;

            // Issuing another Getllar while an address is already reserved
            // causes the existing reservation to be lost
            if (_lastReservedAddress != 0 && srcAddress != _lastReservedAddress)
            {
                SetEventStat(EventStat.Lr);
                MemoryManager.InvalidateReservations(_lastReservedAddress, CacheLineSize);
            }

            _lostReservationEvent.Reset();

            unsafe
            {
                // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                Span<byte> dest = GetStorageSpan(destAddress, CacheLineSize);
                MemoryManager.LoadAndReserve(srcAddress, ID, dest, _lostReservationEvent);
            }

            _lastReservedAddress = srcAddress;
            _atomicStat = AtomicStat.GetllarCompleted;

            // Console.WriteLine($"[Spu: 0x{ID:X8}] MFC Getllar: ls = 0x{_lsa:X}, eal = 0x{_eal:X} pc = 0x{State->PC:X}");
        }

        private void Getl()
        {
            HandleListTransfer(toLs: true);
        }

        private void Putl()
        {
            HandleListTransfer(toLs: false);
        }

        private void HandleListTransfer(bool toLs)
        {
            // The basic idea is that each list entry is a transfer
            // which allows to copy contiguous area of local storage to/from discontinuous areas 
            // in the effective address space.

            uint entrySize = (uint)Unsafe.SizeOf<MfcListEntry>();
            uint count = _transferSize / entrySize;
            uint currentEntryPtr = _eal;
            uint ls = _lsa & 0x3FFF0;

            for (uint i = 0; i < count; i++)
            {
                // Read entry
                MfcListEntry entry = ReadStorage<MfcListEntry>(currentEntryPtr);

                // Transfer "size" between ls and ea
                int size = entry.Size & 0x7FFF;
                uint ea = entry.Ea;

                unsafe
                {
                    // SAFETY: The native local storage memory remains valid for the lifetime of the SpuThread.
                    Span<byte> buffer = GetStorageSpan(ls + (ea & 0xF), size);

                    if (toLs)
                    {
                        // ea -> ls
                        MemoryManager.CopyBufferFromVirtualMemory(ea, buffer);
                    }
                    else
                    {
                        // ls -> ea
                        MemoryManager.CopyBufferToVirtualMemory(buffer, ea);
                    }
                }

                // Advance and align ls
                ls += Utility.Align((uint)size, 16);

                // Avance entry ptr
                currentEntryPtr += entrySize;

                // TODO:
                // Preserve the state of the command
                // Set the stall stat flag
                // Somehow wait for a notification event, then continue the transfer
                if ((entry.Sb & 0x80) != 0)
                {
                    Console.WriteLine($"[Spu] ignored stall-and-notify");
                }
            }
        }

        private uint ReadEventStat()
        {
            // A read from the SPU Read Event Status Channel when it has a channel count of 0 results in an SPU stall; 
            // thereby providing a “wait on event” function.

            using (SpuLock.EnterScope())
            {
                if ((_eventStat & _eventMask) != 0)
                {
                    return _eventStat & _eventMask;
                }
            }

            // Currently we only support waiting on reservation lost event
            uint lr = (uint)EventStat.Lr;

            if (_eventMask != lr)
            {
                throw new Exception($"TODO: wait on mask = 0x{_eventMask:X}");
            }

            // We must have a reserved address to wait on
            if (_lastReservedAddress == 0)
            {
                throw new Exception($"TODO: wait on lr event with no reserved address");
            }

            Console.WriteLine($"[Spu: 0x{ID:X8}] waiting on RdEventStat mask = 0x{_eventMask:X} addr = 0x{_lastReservedAddress:X}");

            _lostReservationEvent.Wait();
            _lostReservationEvent.Reset();

            // TODO: Handle channel count stuff

            _lastReservedAddress = 0;
            return SetEventStat(EventStat.Lr) & _eventMask;
        }

        private uint SetEventStat(EventStat value)
        {
            using(SpuLock.EnterScope())
            {
                _eventStat |= (uint)value;
                return _eventStat;
            }
        }

        private uint ClearEventStat(EventStat value)
        {
            using(SpuLock.EnterScope())
            {
                _eventStat &= ~(uint)value;
                return _eventStat;
            }
        }

        private uint AcknowledgeEventStat(uint value)
        {
            using(SpuLock.EnterScope())
            {
                _eventStat &= ~value;
                return _eventStat;
            }
        }

        private void WriteOutIntrMbox(uint info)
        {
            ulong code = info >> 24;
            ulong equeuePort = code & 0x3F;

            ulong data0 = (info & 0xFFFFFF) | (equeuePort << 32);

            if (!_outMBox.TryTake(out uint data1))
            {
                throw new Exception($"[Spu] unexpected WrOutIntrMbox on empty OutMbox");
            }

            uint eflagId = data1;

            if (code < 64)
            {
                // sys_spu_thread_send_event
                WriteEqueue((uint)equeuePort, data0, data1, writeMbox: true);
            } 
            else if (code < 128)
            {
                // sys_spu_thread_throw_event
                WriteEqueue((uint)equeuePort, data0, data1, writeMbox: false);
            }
            else if (code == 128)
            {
                // sys_event_flag_set_bit
                WriteEFlag(eflagId, info, writeMbox: true);
            }
            else if (code == 192)
            {
                // sys_event_flag_set_bit_impatient
                WriteEFlag(eflagId, info, writeMbox: false);
            }
            else
            {
                throw new NotImplementedException($"[Spu] WriteOutIntrMbox code = {code}");
            }
        }

        private void WriteEqueue(uint port, ulong data0, ulong data1, bool writeMbox)
        {
            Lv2EventQueue? equeue = _ports[port] ?? throw new InvalidOperationException($"[Spu] unexpected WrOutIntrMbox on non assigned port");

            Lv2EventPort.SysEventData eventData = new()
            {
                Source = SysSpu.SysSpuThreadEventUserKey,
                Data1 = ID,
                Data2 = data0,
                Data3 = data1,
            };

            equeue.Send(eventData);

            if (writeMbox)
            {
                WriteInMbox(CellOk);
            }

            Console.WriteLine($"[Spu] WriteOutIntrMbox -> equeue: 0x{equeue.Handle:X8}");
        }

        private void WriteEFlag(uint port, ulong value, bool writeMbox)
        {
            if (!_sysEventFlag.TryGetEventFlag(port, out Lv2EventFlag? eflag))
            {
                throw new Exception($"[Spu] cannot get event flag: 0x{port:X}");
            }

            ulong flag = 1u << (int)(value & 0xffffff);
            eflag.Set(flag);

            if (writeMbox)
            {
                WriteInMbox(CellOk);
            }

            Console.WriteLine($"[Spu] WriteOutIntrMbox -> eflag: 0x{port:X8}");
        }

        private void GroupExit(uint status)
        {
            // Make sure this SPU thread is a member of a group
            if (_ownerGroup == null)
            {
                throw new InvalidOperationException($"[SPU-{ThreadName}] Invalid group exit -- owner group is null");
            }

            _ownerGroup.GroupExit((int)status);
        }

        internal void Stop(int code)
        {
            uint exitStatus;

            switch (code)
            {
                // Group Exit
                case 0x101:
                    if (!_outMBox.TryTake(out exitStatus))
                    {
                        Console.WriteLine($"[SPU-{ThreadName}] Couldn't get exit status from _outMBox");
                    }

                    Console.WriteLine($"[SPU-{ThreadName}] Stop: 0x{code:X} Exit Status: 0x{exitStatus:X}");
                    GroupExit(exitStatus);
                    break;

                // Thread Exit
                case 0x102:
                    if (!_outMBox.TryTake(out exitStatus))
                    {
                        Console.WriteLine($"[SPU-{ThreadName}] Couldn't get exit status from _outMBox");
                    }

                    Console.WriteLine($"[SPU-{ThreadName}] Stop: 0x{code:X} Exit Status: 0x{exitStatus:X}");
                    LocalCts.Cancel();
                    break;
            }
        }

        internal void StepDecrementer()
        {
            if (_decrementerEnabled && _decrementer >= 0)
            {
                _decrementer--;
            }
        }

        internal void PrintGPRs()
        {
            for (int i = 0; i < 128; i++)
            {
                Console.WriteLine($"R{i} = 0x{State->GPR[i].UInts[3]:X8} 0x{State->GPR[i].UInts[2]:X8} 0x{State->GPR[i].UInts[1]:X8} 0x{State->GPR[i].UInts[0]:X8}");
            }
        }

        public void Dispose()
        {
            _stateHandle.Dispose();
            _lsHandle.Dispose();
        }
    }
}
