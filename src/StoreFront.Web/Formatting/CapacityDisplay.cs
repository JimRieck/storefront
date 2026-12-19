using MudBlazor;

namespace StoreFront.Web.Formatting;

public static class CapacityDisplay
{
    public static Color SourceColor(string source) => source switch
    {
        "Override" => Color.Info,
        "ShutOff" => Color.Error,
        "NoSchedule" => Color.Warning,
        _ => Color.Default,
    };

    public static double Percent(int committed, int max) => max <= 0 ? 0 : Math.Min(100, committed * 100.0 / max);

    public static Color LoadColor(int committed, int max) => max <= 0 || committed >= max ? Color.Warning : Color.Primary;
}
