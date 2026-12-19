using StoreFront.Domain.Intake;
using StoreFront.Domain.Messages;

namespace StoreFront.Api.Intake;

public sealed record IntakeLogEntry(int Sequence, OrderMessage Message, IntakeResult Result);
