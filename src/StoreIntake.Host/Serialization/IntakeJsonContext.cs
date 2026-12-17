using System.Text.Json;
using System.Text.Json.Serialization;
using StoreIntake.Core.Configuration;
using StoreIntake.Host.Api;
using StoreIntake.Core.Messages;
using StoreIntake.Host.Publishing;

namespace StoreIntake.Host.Serialization;

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web, UseStringEnumConverter = true)]
[JsonSerializable(typeof(CapacityConfig))]
[JsonSerializable(typeof(List<OrderMessage>))]
[JsonSerializable(typeof(List<OrderLine>))]
[JsonSerializable(typeof(DecisionMessage))]
[JsonSerializable(typeof(StoreCapacityResponse))]
public sealed partial class IntakeJsonContext : JsonSerializerContext;
