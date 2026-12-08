namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal ref struct RsxFifoCommand
        {
            private uint _currentCommand;
            private int _currentIndex;
            private readonly ReadOnlySpan<uint> _parameters;
            private bool _isCleared;

            internal RsxCommand BaseCommand { get; }

            internal readonly uint CurrentCommand => _currentCommand;
            internal readonly bool IsCompleted => _currentIndex == _parameters.Length || _isCleared;

            internal RsxFifoCommand(RsxCommand command, ReadOnlySpan<uint> parameters)
            {
                BaseCommand = command;
                _parameters = parameters;
                _currentCommand = BaseCommand.MethodRegister;
            }

            internal uint ReadNextParameter() => _parameters[_currentIndex++];

            internal void ClearFifo() => _isCleared = true;

            internal void UpdateCommand()
            {
                if (!BaseCommand.NonIncrement)
                {
                    _currentCommand += 4;
                }
            }
        }
    }
}

