namespace Snip.Gdu.Scanner.Unix;

/// <summary>An <see cref="IUnixFileStatusReader"/> that answers from a table of paths, and refuses every other path.</summary>
internal sealed class FakeUnixFileStatusReader : IUnixFileStatusReader
{
    private readonly Dictionary<string, UnixFileStatus> _statuses = new(StringComparer.Ordinal);

    public FakeUnixFileStatusReader Add(string path, UnixFileStatus status)
    {
        _statuses[path] = status;
        return this;
    }

    public UnixFileStatus? ReadWithoutFollowing(string path) => _statuses.TryGetValue(path, out UnixFileStatus status) ? status : null;
}
