namespace StoreIntake.Host.Publishing;

// The reason codes OMS expects on OrderRejected events.
public static class WireReasonCodes
{
    public const string NoOrderCapacity = "NO_ORDER_CAPACITY";
    public const string NoItemCapacity = "NO_ITEM_CAPACITY";
    public const string CarrierUnavailable = "CARRIER_UNAVAILABLE";
    public const string PastCutoff = "PAST_CUTOFF";
    public const string StoreShutOff = "STORE_SHUT_OFF";
    public const string InvalidOrder = "INVALID_ORDER";
}
