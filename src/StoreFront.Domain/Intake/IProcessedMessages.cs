namespace StoreFront.Domain.Intake;

public interface IProcessedMessages
{
    bool Contains(string messageId);

    bool Add(string messageId);
}
