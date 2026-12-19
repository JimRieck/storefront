namespace StoreFront.Domain.Intake;

public interface IKeyedLock
{
    Task<IAsyncDisposable> AcquireAsync(string key, CancellationToken cancellationToken);
}
