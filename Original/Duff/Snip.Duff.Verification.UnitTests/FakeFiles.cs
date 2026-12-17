namespace Snip.Duff.Verification;

/// <summary>An in-memory file system for the splitter: contents, open failures and read failures by path.</summary>
internal sealed class FakeFiles
{
    public Dictionary<string, byte[]> Contents { get; } = [];

    public Dictionary<string, Exception> OpenFailures { get; } = [];

    public Dictionary<string, byte[]> ReadFailures { get; } = [];

    public List<string> Opened { get; } = [];

    public Stream Open(string path)
    {
        Opened.Add(path);
        if (OpenFailures.TryGetValue(path, out Exception? failure))
        {
            throw failure;
        }

        return ReadFailures.TryGetValue(path, out byte[]? prefix)
            ? new FailingReadStream(prefix)
            : new MemoryStream(Contents[path]);
    }
}
