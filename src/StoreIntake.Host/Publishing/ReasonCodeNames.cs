using StoreIntake.Core.Decisions;

namespace StoreIntake.Host.Publishing;

// Maps the domain enum to the wire codes, kept out of Core so the enum stays idiomatic C#.
public static class ReasonCodeNames
{
    public static string ToWireCode(this ReasonCode code) => code switch
    {
        ReasonCode.NoOrderCapacity => WireReasonCodes.NoOrderCapacity,
        ReasonCode.NoItemCapacity => WireReasonCodes.NoItemCapacity,
        ReasonCode.CarrierUnavailable => WireReasonCodes.CarrierUnavailable,
        ReasonCode.PastCutoff => WireReasonCodes.PastCutoff,
        ReasonCode.StoreShutOff => WireReasonCodes.StoreShutOff,
        ReasonCode.InvalidOrder => WireReasonCodes.InvalidOrder,
        _ => throw new ArgumentOutOfRangeException(nameof(code), code, "No wire code for this reason"),
    };
}
