using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Intake;

public sealed record IntakeResult(string MessageId, string? OrderId, int Version, IntakeOutcome Outcome, OrderDecision? Decision);
