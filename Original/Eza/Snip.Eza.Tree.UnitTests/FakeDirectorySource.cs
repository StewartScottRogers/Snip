using Snip.Eza.Metadata;
using Snip.Eza.Sorting;

namespace Snip.Eza.Tree.UnitTests;

/// <summary>An in-memory directory tree whose symbolic links resolve as a file system's would.</summary>
internal sealed class FakeDirectorySource : IEzaDirectorySource
{
    private readonly Dictionary<string, EzaEntry[]> directories = [];
    private readonly Dictionary<string, string> links = [];
    private readonly Dictionary<string, Exception> failures = [];

    public static string P(params string[] parts) => Path.Join(parts);

    public static EzaEntry File(string name) => new(name, new EntryMetadata(EntryKind.File, 1));

    public static EzaEntry Directory(string name) => new(name, new EntryMetadata(EntryKind.Directory, 0));

    public static EzaEntry Link(string name, bool toDirectory) =>
        new(name, new EntryMetadata(EntryKind.Symlink, 0)) { LinksToDirectory = toDirectory };

    /// <summary>
    /// The directory eza 0.23.5 was measured on: <c>r</c> holding a.txt, b (c.txt, d (e.txt), up -> r), f (empty),
    /// lb -> r/b, lf -> r/a.txt and z.txt, each directory given in a scrambled order.
    /// </summary>
    public static FakeDirectorySource Measured() => new FakeDirectorySource()
        .WithDirectory("r", File("z.txt"), Link("lf", toDirectory: false), Directory("b"), File("a.txt"), Link("lb", toDirectory: true), Directory("f"))
        .WithDirectory(P("r", "b"), Link("up", toDirectory: true), Directory("d"), File("c.txt"))
        .WithDirectory(P("r", "b", "d"), File("e.txt"))
        .WithDirectory(P("r", "f"))
        .WithLink(P("r", "b", "up"), "r")
        .WithLink(P("r", "lb"), P("r", "b"));

    public FakeDirectorySource WithDirectory(string path, params EzaEntry[] entries)
    {
        directories[path] = entries;
        return this;
    }

    public FakeDirectorySource WithFailure(string path, Exception failure)
    {
        failures[path] = failure;
        return this;
    }

    public FakeDirectorySource WithLink(string path, string target)
    {
        links[path] = target;
        return this;
    }

    public IReadOnlyList<EzaEntry> ReadEntries(string directoryPath) =>
        failures.TryGetValue(directoryPath, out Exception? failure) ? throw failure : directories[IdentityOf(directoryPath)];

    public string IdentityOf(string directoryPath)
    {
        string identity = string.Empty;
        foreach (string part in directoryPath.Split('/', '\\'))
        {
            identity = Path.Join(identity, part);
            identity = links.GetValueOrDefault(identity, identity);
        }

        return identity;
    }
}
