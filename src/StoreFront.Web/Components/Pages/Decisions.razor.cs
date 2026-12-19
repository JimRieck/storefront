using Microsoft.AspNetCore.Components;
using StoreFront.Contracts;
using StoreFront.Web.Services;

namespace StoreFront.Web.Components.Pages;

public partial class Decisions
{
    private const string AllStores = "*";

    private IReadOnlyList<StoreSummaryResponse> _stores = [];
    private IReadOnlyList<DecisionResponse> _decisions = [];
    private string _storeFilter = AllStores;
    private string? _error;
    private bool _loading;

    [Inject]
    private StoreFrontApiClient Api { get; set; } = default!;

    protected override async Task OnInitializedAsync()
    {
        try
        {
            _stores = await Api.GetStoresAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _error = $"The StoreFront API is unreachable: {ex.Message}";
            return;
        }

        await LoadAsync();
    }

    private async Task OnStoreFilterChangedAsync(string storeFilter)
    {
        _storeFilter = storeFilter;
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        try
        {
            _decisions = await Api.GetDecisionsAsync(_storeFilter == AllStores ? null : _storeFilter, CancellationToken.None);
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
