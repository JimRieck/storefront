namespace StoreIntake.Core.Capacity;

public sealed record CommittedLoad(int Orders, int Items)
{
    public static readonly CommittedLoad Empty = new(0, 0);

    public CommittedLoad Add(int items) => new(Orders + 1, Items + items);

    public CommittedLoad Remove(int items) => new(Orders - 1, Items - items);
}
