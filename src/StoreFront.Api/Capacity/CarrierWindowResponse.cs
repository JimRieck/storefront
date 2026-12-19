namespace StoreFront.Api.Capacity;

public sealed record CarrierWindowResponse(string CarrierCode, bool BlackedOut, DateTimeOffset CutoffLocal, DateTimeOffset CutoffUtc, DateTimeOffset StagingDeadlineLocal, DateTimeOffset StagingDeadlineUtc);
