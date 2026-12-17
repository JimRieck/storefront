namespace StoreIntake.Host.Api;

public sealed record CarrierWindowResponse(string CarrierCode, DateTimeOffset CutoffLocal, DateTime CutoffUtc, DateTimeOffset StagingDeadlineLocal, DateTime StagingDeadlineUtc);
