namespace Performance.App.UnitTests.Setup;

/// <summary>
/// Waits for a condition set by store effects. Effects resume on the test's synchronization context,
/// which xUnit may run on another thread, so their result can land just after the task they wait for completes.
/// </summary>
public static class Eventually
{
    public static async Task Until(Func<bool> condition, int timeoutMilliseconds = 5000)
    {
        var deadline = Environment.TickCount64 + timeoutMilliseconds;
        while (!condition())
        {
            if (Environment.TickCount64 > deadline) throw new TimeoutException("The store did not reach the expected state in time.");
            await Task.Delay(5);
        }
    }
}
