using StoreIntake.ServiceDefaults;

const string StoreIntakeResource = "storeintake";
const string StoreIntakeProjectPath = "../StoreIntake.Host/StoreIntake.Host.csproj";

// The service has no page at "/", so the dashboard links open a sample capacity query instead.
const string SampleCapacityPath = "/stores/101/capacity/2026-11-23";
const string SampleCapacityText = "Capacity: store 101, Nov 23";
string[] endpointNames = ["https", "http"];

var builder = DistributedApplication.CreateBuilder(args);

var storeIntake = builder.AddDotnetProject(StoreIntakeResource, StoreIntakeProjectPath).WithHttpHealthCheck(HealthEndpoints.Ready);

foreach (var endpointName in endpointNames)
{
    storeIntake.WithUrlForEndpoint(endpointName, url => { url.Url = SampleCapacityPath; url.DisplayText = $"{SampleCapacityText} ({endpointName})"; });
}

builder.Build().Run();
