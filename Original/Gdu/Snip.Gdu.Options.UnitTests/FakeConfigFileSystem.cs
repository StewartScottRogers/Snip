namespace Snip.Gdu.Options;

/// <summary>An in-memory <see cref="IGduConfigFileSystem"/>: files by path, a home directory, a system config path.</summary>
internal sealed class FakeConfigFileSystem : IGduConfigFileSystem
{
    public Dictionary<string, string> Files { get; } = [];

    public Dictionary<string, string> Unreadable { get; } = [];

    public string? Home { get; init; } = "home";

    public string? SystemConfigPath { get; init; }

    public string? HomeError { get; init; } = "$HOME is not defined";

    public string? HomeDirectory(out string? error)
    {
        error = Home is null ? HomeError : null;
        return Home;
    }

    public bool FileExists(string path) => Files.ContainsKey(path);

    public GduConfigFileRead ReadFile(string path)
    {
        if (Files.TryGetValue(path, out string? text))
        {
            return GduConfigFileRead.Read(text);
        }

        return Unreadable.TryGetValue(path, out string? error)
            ? GduConfigFileRead.Failed(error, false)
            : GduConfigFileRead.Failed($"open {path}: The system cannot find the file specified.", true);
    }
}
