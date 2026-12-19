using StoreFront.Domain.Messages;

namespace StoreFront.Infrastructure.Messaging;

public interface IMessageSource
{
    IAsyncEnumerable<OrderMessage> ReadAllAsync(CancellationToken cancellationToken);
}
