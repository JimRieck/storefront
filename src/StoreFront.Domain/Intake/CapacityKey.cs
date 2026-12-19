namespace StoreFront.Domain.Intake;

public readonly record struct CapacityKey(string StoreId, DateOnly ShipDate)
{
    public override string ToString() => $"{StoreId}|{ShipDate:yyyy-MM-dd}";
}
