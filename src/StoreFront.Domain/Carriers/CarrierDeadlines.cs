namespace StoreFront.Domain.Carriers;

public sealed record CarrierDeadlines(string CarrierCode, DateTimeOffset CutoffLocal, DateTimeOffset StagingDeadlineLocal)
{
    public DateTimeOffset CutoffUtc => CutoffLocal.ToUniversalTime();

    public DateTimeOffset StagingDeadlineUtc => StagingDeadlineLocal.ToUniversalTime();
}
