using System.Text.Json;
using StoreFront.Contracts;
using StoreFront.Domain.Events;
using StoreFront.Infrastructure.Messaging;

namespace StoreFront.Api.Decisions;

public static class DecisionEndpoints
{
    public static IEndpointRouteBuilder MapDecisionEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/decisions", GetDecisions);
        return endpoints;
    }

    private static IReadOnlyList<DecisionResponse> GetDecisions(InMemoryDecisionBus bus, string? storeId) =>
        bus.Published
            .Where(decision => string.IsNullOrEmpty(storeId) || decision.StoreId == storeId)
            .OrderBy(decision => decision.DecidedAt)
            .ThenBy(decision => decision.MessageId, StringComparer.Ordinal)
            .Select(ToResponse)
            .ToList();

    private static DecisionResponse ToResponse(DecisionEvent decision)
    {
        var rejected = decision as OrderRejected;
        var reasons = rejected?.Reasons.Select(reason => JsonNamingPolicy.SnakeCaseUpper.ConvertName(reason.ToString())).ToList() ?? [];
        var outcome = rejected is null ? "Accepted" : "Rejected";
        return new DecisionResponse(decision.MessageId, decision.OrderId, decision.Version, decision.StoreId, decision.Carrier, decision.ShipDate, outcome, decision.Items, reasons, rejected?.Details ?? [], decision.DecidedAt);
    }
}
