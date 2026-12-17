namespace StoreIntake.Host.Api;

public static class ApiRoutes
{
    public const string Health = "/health";
    public const string StoreCapacity = "/stores/{storeId}/capacity/{date}";
}
