namespace Snip.Gdu.Scanner.Unix;

/// <summary>An <see cref="IUnixDirectoryReader"/> that answers from tables of paths.</summary>
internal sealed class FakeUnixDirectoryReader : IUnixDirectoryReader
{
    public Dictionary<string, UnixDirectoryListing> Listings { get; } = new(StringComparer.Ordinal);

    public Dictionary<string, string> Links { get; } = new(StringComparer.Ordinal);

    public UnixDirectoryListing Read(string path) => Listings.GetValueOrDefault(path) ?? new UnixDirectoryListing([], "no such file or directory");

    public string? ReadLinkText(string path) => Links.GetValueOrDefault(path);
}
