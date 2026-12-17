using StoreIntake.Core.Decisions;

namespace StoreIntake.Host.Publishing;

// The wire codes OMS expects, kept out of Core so the domain enum stays idiomatic C#.
public static class ReasonCodeNames
{
    public static string ToWireCode(this ReasonCode code) => code switch
    {
        ReasonCode.NoOrderCapacity => "NO_ORDER_CAPACITY",
        ReasonCode.NoItemCapacity => "NO_ITEM_CAPACITY",
        ReasonCode.CarrierUnavailable => "CARRIER_UNAVAILABLE",
        ReasonCode.PastCutoff => "PAST_CUTOFF",
        ReasonCode.StoreShutOff => "STORE_SHUT_OFF",
        ReasonCode.InvalidOrder => "INVALID_ORDER",
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "No wire code for this reason"),
    };
}
