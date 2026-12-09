using PS3Sharp.Common;
using PS3Sharp.GuestMemory;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal ref struct RsxFifoCommand
        {
            private readonly MemoryManager _memoryManager;
            private readonly uint _baseAddress;
            private readonly uint _increment;
            private uint _currentIndex;
            private bool _isCleared;

            internal RsxCommand BaseCommand { get; }
            internal uint CurrentCommand { get; private set; }
            internal uint ParameterCount { get; }

            internal readonly bool IsCompleted => _currentIndex >= ParameterCount || _isCleared;

            internal RsxFifoCommand(RsxCommand command, uint address, MemoryManager memoryManager)
            {
                _memoryManager = memoryManager;
                _baseAddress = address;
                _increment = BaseCommand.NonIncrement ? 0U : 4U;

                BaseCommand = command;
                CurrentCommand = BaseCommand.MethodRegister;
                ParameterCount = BaseCommand.MethodCount;
            }

            internal void ClearFifo() => _isCleared = true;

            internal void UpdateCommand() => CurrentCommand += _increment;

            internal uint ReadNextParameter()
            {
                // Bounds check
                if (_currentIndex >= ParameterCount)
                {
                    throw new IndexOutOfRangeException($"[RsxFifo] IndexOutOfRangeException: ParameterCount = {ParameterCount} _currentIndex = {_currentIndex}");
                }

                uint parameter = _memoryManager.Read<BigEndian<uint>>(_baseAddress + (_currentIndex * 4));
                _currentIndex++;

                return parameter;
            }
        }
    }
}

