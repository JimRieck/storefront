namespace StoreFront.Infrastructure.Persistence;

internal sealed class SemaphoreReleaser(SemaphoreSlim semaphore) : IAsyncDisposable
{
    private int _released;

    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _released, 1) == 0)
        {
            semaphore.Release();
        }

        return ValueTask.CompletedTask;
    }
}
