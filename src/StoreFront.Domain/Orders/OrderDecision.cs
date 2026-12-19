namespace StoreFront.Domain.Orders;

public sealed record OrderDecision(bool Accepted, IReadOnlyList<ReasonCode> Reasons, IReadOnlyList<string> Details)
{
    public static OrderDecision Accept() => new(true, [], []);

    public static OrderDecision Reject(IReadOnlyList<ReasonCode> reasons, IReadOnlyList<string> details) =>
        new(false, reasons, details);
}
