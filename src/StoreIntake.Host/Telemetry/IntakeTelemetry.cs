using System.Diagnostics;
using System.Diagnostics.Metrics;
using StoreIntake.Core.Intake;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Host.Telemetry;

// One span per processed message and a decisions counter by outcome and reason, shown in the Aspire dashboard.
public static class IntakeTelemetry
{
    public const string SourceName = "StoreIntake.Intake";
    public const string ProcessMessageActivity = "ProcessOrderMessage";
    public const string DecisionsMetric = "storeintake.decisions";

    public const string MessageIdTag = "storeintake.message_id";
    public const string OrderIdTag = "storeintake.order_id";
    public const string StoreIdTag = "storeintake.store_id";
    public const string OutcomeTag = "storeintake.outcome";
    public const string ReasonCodesTag = "storeintake.reason_codes";

    private const string ReasonCodeSeparator = ",";

    private static readonly ActivitySource ActivitySource = new(SourceName);
    private static readonly Meter Meter = new(SourceName);
    private static readonly Counter<long> Decisions = Meter.CreateCounter<long>(DecisionsMetric, description: "Order messages processed, by outcome and reason codes");

    public static Activity? StartProcessing(OrderMessage message) => ActivitySource.StartActivity(ProcessMessageActivity)?.SetTag(MessageIdTag, message.MessageId).SetTag(OrderIdTag, message.OrderId).SetTag(StoreIdTag, message.Payload?.StoreId);

    public static void RecordResult(Activity? activity, IntakeResult result)
    {
        var outcome = result.Outcome.ToString();
        var reasonCodes = string.Join(ReasonCodeSeparator, result.Reasons.Select(r => r.ToWireCode()));
        activity?.SetTag(OutcomeTag, outcome).SetTag(ReasonCodesTag, reasonCodes);
        Decisions.Add(1, new KeyValuePair<string, object?>(OutcomeTag, outcome), new KeyValuePair<string, object?>(ReasonCodesTag, reasonCodes));
    }
}
