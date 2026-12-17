using StoreIntake.Core.Decisions;
using StoreIntake.Core.Messages;

namespace StoreIntake.Core.Intake;

public sealed record OrderRecord(string OrderId, int Version, OrderPayload Payload, IReadOnlyList<ReasonCode> Reasons, string LastMessageId)
{
    public bool IsAccepted => Reasons.Count == 0;
}
