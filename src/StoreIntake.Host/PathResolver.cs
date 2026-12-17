namespace StoreIntake.Host;

public static class PathResolver
{
    // Input files are copied next to the app, so they resolve the same from Visual Studio, dotnet run or tests.
    public static string Input(string path) => Path.IsPathRooted(path) ? path : Path.Combine(AppContext.BaseDirectory, path);

    public static string Output(string path)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        return fullPath;
    }
}
