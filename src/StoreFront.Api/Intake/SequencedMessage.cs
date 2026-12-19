using StoreFront.Domain.Messages;

namespace StoreFront.Api.Intake;

public sealed record SequencedMessage(int Sequence, OrderMessage Message);
