using Snip.Gdu.Options;

namespace Snip.Gdu;

/// <summary>An in-memory <see cref="IGduConfigFileSystem"/>: no system file, home directory /home, files by path.</summary>
internal sealed class FakeConfigFileSystem : IGduConfigFileSystem
{
    public Dictionary<string, string> Files { get; } = [];

    public string? SystemConfigPath => null;

    public string? HomeDirectory(out string? error)
    {
        error = null;
        return "/home";
    }

    public bool FileExists(string path) => Files.ContainsKey(path);

    public GduConfigFileRead ReadFile(string path) => Files.TryGetValue(path, out string? text)
        ? GduConfigFileRead.Read(text)
        : GduConfigFileRead.Failed($"open {path}: no such file or directory", true);
}
