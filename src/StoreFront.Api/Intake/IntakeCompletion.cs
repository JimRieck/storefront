namespace StoreFront.Api.Intake;

public sealed class IntakeCompletion
{
    private readonly TaskCompletionSource _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task Completed => _completion.Task;

    public void SetCompleted() => _completion.TrySetResult();

    public void SetFailed(Exception exception) => _completion.TrySetException(exception);
}
