namespace StoreFront.Infrastructure.Messaging;

public sealed class IntakeOptions
{
    public const string SectionName = "Intake";

    public string MessagesPath { get; set; } = "data/order-messages.json";

    public string ConfigPath { get; set; } = "data/capacity-config.json";

    public string OutputPath { get; set; } = "out/decisions.jsonl";

    public int WorkerCount { get; set; } = 4;

    public static string Resolve(string path) =>
        Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);
}
