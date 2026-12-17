namespace StoreIntake.Core.Carriers;

// Times carry the store's local UTC offset, so one value gives both local time and UTC.
public sealed record CarrierWindow(string CarrierCode, DateTimeOffset Cutoff, DateTimeOffset StagingDeadline);
