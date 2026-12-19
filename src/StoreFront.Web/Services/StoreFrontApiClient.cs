using System.Globalization;
using System.Net.Http.Json;
using StoreFront.Contracts;

namespace StoreFront.Web.Services;

public sealed class StoreFrontApiClient(HttpClient httpClient)
{
    public async Task<IReadOnlyList<StoreSummaryResponse>> GetStoresAsync(CancellationToken cancellationToken) =>
        await httpClient.GetFromJsonAsync<List<StoreSummaryResponse>>("stores", cancellationToken) ?? [];

    public Task<CapacitySnapshotResponse?> GetCapacityAsync(string storeId, DateOnly date, CancellationToken cancellationToken) =>
        httpClient.GetFromJsonAsync<CapacitySnapshotResponse>($"stores/{Uri.EscapeDataString(storeId)}/capacity/{date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}", cancellationToken);

    public async Task<IReadOnlyList<DecisionResponse>> GetDecisionsAsync(string? storeId, CancellationToken cancellationToken)
    {
        var path = string.IsNullOrEmpty(storeId) ? "decisions" : $"decisions?storeId={Uri.EscapeDataString(storeId)}";
        return await httpClient.GetFromJsonAsync<List<DecisionResponse>>(path, cancellationToken) ?? [];
    }
}
