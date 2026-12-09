using PS3Sharp.Common;
using PS3Sharp.GuestMemory;
using static PS3Sharp.Cell.Rsx.RsxConstants;

namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal ref struct RsxFifoCommand
        {
            private readonly MemoryManager _memoryManager;
            private readonly uint _baseAddress;
            private readonly int _increment;
            private int _currentIndex;
            private bool _isCleared;

            internal readonly RsxCommand BaseCommand { get; }
            internal readonly int ParameterCount { get; }
            internal NvCommand CurrentCommand { get; private set; }

            internal readonly bool IsCompleted => _currentIndex >= ParameterCount || _isCleared;

            internal RsxFifoCommand(RsxCommand command, uint address, MemoryManager memoryManager)
            {
                _memoryManager = memoryManager;
                _baseAddress = address;
                _increment = BaseCommand.NonIncrement ? 0 : 4;

                BaseCommand = command;
                CurrentCommand = BaseCommand.MethodRegister;
                ParameterCount = BaseCommand.MethodCount;
            }

            internal void ClearFifo() => _isCleared = true;

            internal void UpdateCommand() => CurrentCommand += _increment;

            internal uint ReadNextParameter()
            {
                // Bounds check
                if (_currentIndex >= ParameterCount || _currentIndex < 0)
                {
                    throw new IndexOutOfRangeException($"[RsxFifo] IndexOutOfRangeException: ParameterCount = {ParameterCount} _currentIndex = {_currentIndex}");
                }

                uint parameter = _memoryManager.Read<BigEndian<uint>>(_baseAddress + ((uint)_currentIndex * 4));
                _currentIndex++;

                return parameter;
            }
        }
    }
}

