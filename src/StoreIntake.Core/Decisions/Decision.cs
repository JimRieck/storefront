namespace StoreIntake.Core.Decisions;

public sealed record Decision(IReadOnlyList<ReasonCode> Reasons)
{
    public static readonly Decision Accepted = new([]);

    public bool IsAccepted => Reasons.Count == 0;
}
