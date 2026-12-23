namespace DeadOpsArcade3D.Tests.Tools;

using System.Diagnostics;

/// <summary>Waits for something that must happen. A test never relies on a fixed pause</summary>
public static class Wait
{
    /// <summary>Far more than needed, for a very busy PC. Only a test that fails lasts that long</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(15);

    private const int INTERVAL_MS = 5;

    /// <summary>Waits until the condition is true, and fails if it never is</summary>
    /// <param name="condition">What must happen</param>
    /// <param name="description">Written in the result if it does not happen</param>
    /// <param name="timeout">DefaultTimeout if null</param>
    public static async Task Until(Func<bool> condition, string description, TimeSpan? timeout = null)
    {
        Stopwatch time = Stopwatch.StartNew();
        while (!condition())
        {
            if (time.Elapsed > (timeout ?? DefaultTimeout)) Assert.Fail($"After {time.Elapsed.TotalSeconds:0} s, still not true: {description}");
            await Task.Delay(INTERVAL_MS);
        }
    }
}
