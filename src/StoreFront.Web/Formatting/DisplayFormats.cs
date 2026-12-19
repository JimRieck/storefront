using System.Globalization;

namespace StoreFront.Web.Formatting;

public static class DisplayFormats
{
    public static string Date(DateOnly date) => date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    public static string Date(DateOnly? date) => date is { } value ? Date(value) : "—";

    public static string LocalTime(DateTimeOffset time) => time.ToString("MM/dd/yyyy HH:mm zzz", CultureInfo.InvariantCulture);

    public static string Weekday(DateOnly date) => date.ToString("dddd", CultureInfo.InvariantCulture);
}
