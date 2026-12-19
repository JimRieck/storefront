using MudBlazor.Services;
using StoreFront.Web.Components;
using StoreFront.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddMudServices();

// "https+http://api" is resolved by Aspire service discovery; set StoreFrontApi:BaseUrl to run the web app on its own.
var apiBaseUrl = builder.Configuration["StoreFrontApi:BaseUrl"] ?? "https+http://api";
builder.Services.AddHttpClient<StoreFrontApiClient>(client => client.BaseAddress = new Uri(apiBaseUrl));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
app.MapDefaultEndpoints();

app.Run();
