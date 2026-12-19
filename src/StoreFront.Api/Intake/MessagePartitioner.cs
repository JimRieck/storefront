using System.Text;
using StoreFront.Domain.Messages;

namespace StoreFront.Api.Intake;

public static class MessagePartitioner
{
    private const uint FnvOffsetBasis = 2166136261u;
    private const uint FnvPrime = 16777619u;

    public static string KeyFor(OrderMessage message) =>
        message.Payload is { } payload ? $"{payload.StoreId}|{payload.ShipDate}" : message.OrderId ?? string.Empty;

    // FNV-1a: string.GetHashCode is randomized per process, so it cannot give a stable partition.
    public static int IndexFor(string partitionKey, int partitionCount)
    {
        var keyHash = FnvOffsetBasis;
        foreach (var keyByte in Encoding.UTF8.GetBytes(partitionKey))
        {
            keyHash = (keyHash ^ keyByte) * FnvPrime;
        }

        return (int)(keyHash % (uint)partitionCount);
    }
}
