namespace StoreFront.Domain.Orders;

public sealed record CommittedLoad(int Orders, int Items)
{
    public static readonly CommittedLoad Empty = new(0, 0);
}
