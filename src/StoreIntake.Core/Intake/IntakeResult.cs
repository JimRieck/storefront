using StoreIntake.Core.Decisions;

namespace StoreIntake.Core.Intake;

public sealed record IntakeResult(string MessageId, string OrderId, int Version, IntakeOutcome Outcome, IReadOnlyList<ReasonCode> Reasons, string? Detail = null);
