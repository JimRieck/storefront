namespace StoreIntake.Core.Decisions;

public enum ReasonCode
{
    NoOrderCapacity,
    NoItemCapacity,
    CarrierUnavailable,
    PastCutoff,
    StoreShutOff,
    InvalidOrder,
}
