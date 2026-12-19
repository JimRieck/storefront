using System.Globalization;

namespace StoreFront.Domain;

public static class DisplayFormats
{
    public static string Date(DateOnly date) => date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    public static string LocalTime(DateTimeOffset time) => time.ToString("MM/dd/yyyy HH:mm zzz", CultureInfo.InvariantCulture);
}
