var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("api", "../StoreFront.Api/StoreFront.Api.csproj").WithExternalHttpEndpoints().WithHttpHealthCheck("/health");

// Step 9: the Blazor web project goes here, e.g.
// builder.AddDotnetProject("web", "../StoreFront.Web/StoreFront.Web.csproj").WithExternalHttpEndpoints().WithReference(api).WaitFor(api);

builder.Build().Run();
