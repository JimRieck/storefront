using System.Globalization;
using Microsoft.AspNetCore.Components;
using StoreFront.Contracts;
using StoreFront.Web.Services;

namespace StoreFront.Web.Components.Pages;

public partial class Capacity
{
    private static readonly DateOnly DefaultDate = new(2026, 11, 23);

    private IReadOnlyList<StoreSummaryResponse> _stores = [];
    private string _storeId = string.Empty;
    private DateTime? _date = DefaultDate.ToDateTime(TimeOnly.MinValue);
    private CapacitySnapshotResponse? _snapshot;
    private IReadOnlyList<CapacitySnapshotResponse> _week = [];
    private string? _error;
    private bool _loading;

    [Inject]
    private StoreFrontApiClient Api { get; set; } = default!;

    [SupplyParameterFromQuery(Name = "store")]
    public string? StoreQuery { get; set; }

    [SupplyParameterFromQuery(Name = "date")]
    public string? DateQuery { get; set; }

    protected override async Task OnInitializedAsync()
    {
        if (DateOnly.TryParseExact(DateQuery, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var queryDate))
        {
            _date = queryDate.ToDateTime(TimeOnly.MinValue);
        }

        try
        {
            _stores = await Api.GetStoresAsync(CancellationToken.None);
            _storeId = _stores.Any(store => store.StoreId == StoreQuery) ? StoreQuery! : _stores.FirstOrDefault()?.StoreId ?? string.Empty;
            await LoadAsync();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _error = $"The StoreFront API is unreachable: {ex.Message}";
        }
    }

    private async Task OnStoreChangedAsync(string storeId)
    {
        _storeId = storeId;
        await LoadAsync();
    }

    private async Task OnDateChangedAsync(DateTime? date)
    {
        _date = date;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        if (string.IsNullOrEmpty(_storeId) || _date is null)
        {
            return;
        }

        _loading = true;
        try
        {
            var selectedDate = DateOnly.FromDateTime(_date.Value);
            var days = await Task.WhenAll(Enumerable.Range(0, 7).Select(offset => Api.GetCapacityAsync(_storeId, selectedDate.AddDays(offset), CancellationToken.None)));
            _snapshot = days[0];
            _week = days.OfType<CapacitySnapshotResponse>().ToList();
            _error = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _error = $"The StoreFront API is unreachable: {ex.Message}";
        }
        finally
        {
            _loading = false;
        }
    }
}
