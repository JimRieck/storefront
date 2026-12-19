var builder = DistributedApplication.CreateBuilder(args);

var api = builder.AddDotnetProject("api", "../StoreFront.Api/StoreFront.Api.csproj").WithExternalHttpEndpoints().WithHttpHealthCheck("/health");

builder.AddDotnetProject("web", "../StoreFront.Web/StoreFront.Web.csproj").WithExternalHttpEndpoints().WithHttpHealthCheck("/health").WithReference(api).WaitFor(api);

builder.Build().Run();
