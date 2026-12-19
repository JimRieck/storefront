using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoreFront.Domain.Messages;

namespace StoreFront.Infrastructure.Messaging;

public sealed class JsonFileMessageSource(IOptions<IntakeOptions> options) : IMessageSource
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async IAsyncEnumerable<OrderMessage> ReadAllAsync([EnumeratorCancellation] CancellationToken cancellationToken)
    {
        await using var stream = File.OpenRead(IntakeOptions.Resolve(options.Value.MessagesPath));
        await foreach (var message in JsonSerializer.DeserializeAsyncEnumerable<OrderMessage>(stream, JsonOptions, cancellationToken))
        {
            if (message is not null)
            {
                yield return message;
            }
        }
    }
}
