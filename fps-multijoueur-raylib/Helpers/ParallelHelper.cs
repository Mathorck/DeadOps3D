namespace DeadOpsArcade3D.Helpers;

/// <summary>Spreads the work over the CPU cores, except in a browser, which has a single thread</summary>
public static class ParallelHelper
{
    /// <summary>Calls the action with each number from 0 to count - 1, in any order</summary>
    public static void For(int count, Action<int> action)
    {
        if (OperatingSystem.IsBrowser())
            for (int i = 0; i < count; i++)
                action(i);
        else
            Parallel.For(0, count, action);
    }
}
