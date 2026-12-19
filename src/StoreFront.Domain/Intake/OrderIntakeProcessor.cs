using System.Globalization;
using StoreFront.Domain.Configuration;
using StoreFront.Domain.Messages;
using StoreFront.Domain.Orders;

namespace StoreFront.Domain.Intake;

public sealed class OrderIntakeProcessor(
    CapacityConfig config,
    IOrderStore orders,
    ICapacityLedger ledger,
    IProcessedMessages processed,
    IKeyedLock locks)
{
    public async Task<IntakeResult> ProcessAsync(OrderMessage message, CancellationToken cancellationToken)
    {
        var envelopeErrors = ValidateEnvelope(message, out var shipDate);
        if (envelopeErrors.Count > 0)
        {
            return RejectEnvelope(message, envelopeErrors);
        }

        var request = ToRequest(message, shipDate);
        var newKey = new CapacityKey(request.StoreId, request.ShipDate);

        // Lock order: the order lock first, then capacity locks in ordinal key order. Every caller takes
        // locks in the same order, so two messages can never wait on each other in a cycle.
        await using var orderLock = await locks.AcquireAsync($"order:{message.OrderId}", cancellationToken);
        var existing = orders.Get(message.OrderId);

        var capacityLocks = new List<IAsyncDisposable>();
        try
        {
            var keys = new[] { newKey, existing?.Key ?? newKey }
                .Select(k => k.ToString())
                .Distinct(StringComparer.Ordinal)
                .Order(StringComparer.Ordinal);
            foreach (var key in keys)
            {
                capacityLocks.Add(await locks.AcquireAsync($"cap:{key}", cancellationToken));
            }

            return Decide(message, request, newKey, existing);
        }
        finally
        {
            for (var i = capacityLocks.Count - 1; i >= 0; i--)
            {
                await capacityLocks[i].DisposeAsync();
            }
        }
    }

    private IntakeResult Decide(OrderMessage message, OrderRequest request, CapacityKey newKey, OrderRecord? existing)
    {
        if (processed.Contains(message.MessageId))
        {
            return new IntakeResult(message.MessageId, message.OrderId, message.Version, IntakeOutcome.Duplicate, null);
        }

        // Highest version wins regardless of Created/Updated; an update for an order we have not seen is treated as a create.
        if (existing is not null && existing.Version >= message.Version)
        {
            processed.Add(message.MessageId);
            return new IntakeResult(message.MessageId, message.OrderId, message.Version, IntakeOutcome.Stale, null);
        }

        var accepted = existing is { Decision.Accepted: true } ? existing : null;
        var load = ledger.GetLoad(newKey);
        if (accepted is not null && accepted.Key == newKey)
        {
            load = new CommittedLoad(load.Orders - 1, load.Items - accepted.Request.TotalItems);
        }

        var decision = DecisionEngine.Decide(request, config, load);

        if (accepted is not null)
        {
            ledger.Apply(accepted.Key, -1, -accepted.Request.TotalItems);
        }

        if (decision.Accepted)
        {
            ledger.Apply(newKey, 1, request.TotalItems);
        }

        orders.Save(new OrderRecord(message.OrderId, message.Version, request, decision, message.MessageId));
        processed.Add(message.MessageId);

        var outcome = decision.Accepted ? IntakeOutcome.Accepted : IntakeOutcome.Rejected;
        return new IntakeResult(message.MessageId, message.OrderId, message.Version, outcome, decision);
    }

    private IntakeResult RejectEnvelope(OrderMessage message, IReadOnlyList<string> errors)
    {
        var orderId = string.IsNullOrWhiteSpace(message.OrderId) ? null : message.OrderId;
        if (!string.IsNullOrWhiteSpace(message.MessageId) && !processed.Add(message.MessageId))
        {
            return new IntakeResult(message.MessageId, orderId, message.Version, IntakeOutcome.Duplicate, null);
        }

        var decision = OrderDecision.Reject([ReasonCode.InvalidMessage], errors);
        return new IntakeResult(message.MessageId, orderId, message.Version, IntakeOutcome.Rejected, decision);
    }

    private static List<string> ValidateEnvelope(OrderMessage message, out DateOnly shipDate)
    {
        shipDate = default;
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(message.MessageId))
        {
            errors.Add("messageId is required");
        }

        if (string.IsNullOrWhiteSpace(message.OrderId))
        {
            errors.Add("orderId is required");
        }

        // Enum.TryParse also accepts numeric strings such as "0", so those are rejected explicitly.
        if (!Enum.TryParse<OrderMessageType>(message.Type, ignoreCase: false, out _) || int.TryParse(message.Type, out _))
        {
            errors.Add($"unknown message type '{message.Type}'");
        }

        if (message.Version < 1)
        {
            errors.Add($"version must be 1 or greater, was {message.Version}");
        }

        if (message.Payload is null)
        {
            errors.Add("payload is required");
        }
        else if (!DateOnly.TryParseExact(message.Payload.ShipDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out shipDate))
        {
            errors.Add($"shipDate '{message.Payload.ShipDate}' is not a valid yyyy-MM-dd date");
        }

        return errors;
    }

    private static OrderRequest ToRequest(OrderMessage message, DateOnly shipDate)
    {
        var payload = message.Payload!;
        return new OrderRequest(
            message.OrderId,
            payload.StoreId ?? string.Empty,
            payload.Carrier ?? string.Empty,
            shipDate,
            payload.Items ?? [],
            message.SentAt);
    }
}
