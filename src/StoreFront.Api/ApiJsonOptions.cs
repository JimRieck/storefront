using System.Text.Json;
using System.Text.Json.Serialization;

namespace StoreFront.Api;

public static class ApiJsonOptions
{
    public static void Apply(JsonSerializerOptions options) => options.Converters.Add(new JsonStringEnumConverter());
}
