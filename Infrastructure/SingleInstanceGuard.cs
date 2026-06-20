namespace Win10BottomMenu.Infrastructure;

public sealed class SingleInstanceGuard : IDisposable
{
    private readonly Mutex _mutex;
    private bool _ownsMutex = true;

    private SingleInstanceGuard(Mutex mutex) => _mutex = mutex;

    public static bool TryAcquire(string applicationId, out SingleInstanceGuard? guard)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(applicationId);
        var mutex = new Mutex(true, $"Local\\{applicationId}", out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            guard = null;
            return false;
        }

        guard = new SingleInstanceGuard(mutex);
        return true;
    }

    public void Dispose()
    {
        if (!_ownsMutex) return;
        _mutex.ReleaseMutex();
        _mutex.Dispose();
        _ownsMutex = false;
    }
}
