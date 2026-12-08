namespace PS3Sharp.Cell.Rsx
{
    internal sealed partial class RealitySynthesizer
    {
        internal ref struct RsxFifoCommand
        {
            private readonly ReadOnlySpan<uint> _parameters;
            private int _currentIndex;
            private bool _isCleared;
            private readonly bool _isIncrementing;

            internal RsxCommand BaseCommand { get; }
            internal uint CurrentCommand { get; private set; }

            internal readonly bool IsCompleted => _currentIndex == _parameters.Length || _isCleared;

            internal RsxFifoCommand(RsxCommand command, ReadOnlySpan<uint> parameters)
            {
                BaseCommand = command;
                CurrentCommand = BaseCommand.MethodRegister;
                _parameters = parameters;
                _isIncrementing = !BaseCommand.NonIncrement;
            }

            internal uint ReadNextParameter() => _parameters[_currentIndex++];

            internal void ClearFifo() => _isCleared = true;

            internal void UpdateCommand()
            {
                if (_isIncrementing)
                {
                    CurrentCommand += 4;
                }
            }
        }
    }
}

