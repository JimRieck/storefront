namespace StoreFront.Domain.Orders;

public enum ReasonCode
{
    NoOrderCapacity,
    NoItemCapacity,
    CarrierUnavailable,
    PastCutoff,
    StoreShutOff,
    InvalidMessage,
}
