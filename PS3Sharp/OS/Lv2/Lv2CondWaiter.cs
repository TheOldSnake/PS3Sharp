namespace PS3Sharp.OS.Lv2
{
    internal sealed class Lv2CondWaiter
    {
        internal uint WaiterThreadID { get; }
        internal ManualResetEventSlim Event { get; } = new(false);

        internal Lv2CondWaiter(uint threadID)
        {
            WaiterThreadID = threadID;
        }
    }
}
