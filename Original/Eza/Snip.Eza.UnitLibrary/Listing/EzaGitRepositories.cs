using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Repos;
using Snip.Eza.Git.Status;
using Snip.Eza.Metadata;
using Snip.Eza.Sorting;
using Snip.Eza.Tree;
using Snip.Ignore;

namespace Snip.Eza.Listing;

/// <summary>
/// The repositories one run reads for <c>--git</c>, <c>--git-ignore</c> and <c>--git-repos</c>. Measured on eza 0.23.5: only
/// the repositories the FILE arguments are in are read, in the order given, so a repository met further down a tree or
/// recursion has no status; an argument inside a repository already read adds none, and the first read that holds a path answers for it.
/// </summary>
/// <remarks>
/// A path is looked for under a working tree as it was given and with its links resolved. The two builds differ on a listing
/// reached through a link: the Linux build gives each entry its status, while the Windows build shows <c>--</c> for every entry
/// below a junction. The parent of a working tree's top (<c>..</c> in its <c>-aa</c> listing) takes the top's own status. A
/// repository that cannot be read shows <c>--</c> for every entry and ignores nothing.
/// </remarks>
/// <param name="source">Resolves the links in a path.</param>
/// <param name="readEnvironmentVariable">Reads the variables that say where git's own configuration is.</param>
/// <param name="windows">Whether paths are matched as eza's Windows build matches them.</param>
internal sealed class EzaGitRepositories(IEzaDirectorySource source, Func<string, string?> readEnvironmentVariable, bool windows)
{
    private readonly List<(string Top, GitRepositoryStatus? Status)> repositories = [];
    private readonly Dictionary<string, string> identities = new(StringComparer.Ordinal);

    /// <summary>Reads the repository a FILE argument is in, when it is in one not yet read.</summary>
    /// <param name="path">The argument.</param>
    public void Add(string path)
    {
        if (!Hold(path) && EzaGitRepositoryDiscovery.Find(source.IdentityOf(path)) is { } location)
        {
            string? excludesFile = GlobalExcludesFile(location);
            repositories.Add((location.WorkTreeDirectory, ReadOrNull(() => GitRepositoryStatus.Open(location.WorkTreeDirectory, excludesFile))));
        }
    }

    /// <summary>Returns whether a path is in a repository read.</summary>
    /// <param name="path">The path, as the listing reached it.</param>
    /// <returns><see langword="true"/> when one holds it.</returns>
    public bool Hold(string path) => IndexOf(path) >= 0;

    /// <summary>Returns the status of an entry.</summary>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <param name="isDirectory">Whether it is a directory itself, not a link to one.</param>
    /// <returns>The status; <c>--</c> when no repository read holds it.</returns>
    public GitStatus StatusOf(string path, bool isDirectory)
    {
        int index = IndexOf(path);
        if (index < 0 || repositories[index].Status is not { } status)
        {
            return GitStatus.Unmodified;
        }

        string top = repositories[index].Top;
        string entry = windows ? Path.GetFullPath(path) : PathWithLinksAboveResolved(path);
        return IsWithin(top, entry) ? status.StatusOf(top, isDirectory: true) : status.StatusOf(entry, isDirectory);
    }

    /// <summary>Returns whether <c>--git-ignore</c> leaves an entry out.</summary>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <param name="isDirectory">Whether it is a directory itself, not a link to one.</param>
    /// <returns><see langword="true"/> when its status is <c>-I</c>.</returns>
    public bool IsIgnored(string path, bool isDirectory) => StatusOf(path, isDirectory).Unstaged == GitStatusCode.Ignored;

    /// <summary>Returns the <c>--git-repos</c> summary of a directory.</summary>
    /// <param name="directory">The directory's path.</param>
    /// <returns>The summary; that of no repository when the repository cannot be read.</returns>
    public GitRepositorySummary SummaryOf(string directory)
    {
        string? excludesFile = GitRepositoryLocator.Find(directory) is { } location ? GlobalExcludesFile(location) : null;
        return ReadOrNull(() => GitRepositorySummaryReader.Read(directory, excludesFile)) ?? GitRepositorySummary.NotRepository;
    }

    // What the git library throws for an index, object, HEAD or ref that is missing or malformed.
    private static T? ReadOrNull<T>(Func<T?> read)
        where T : class
    {
        try
        {
            return read();
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or ArgumentException or FormatException)
        {
            return null;
        }
    }

    private static bool IsWithin(string path, string directory) =>
        path.StartsWith(directory, StringComparison.Ordinal)
        && (path.Length == directory.Length || Path.EndsInDirectorySeparator(directory) || path[directory.Length] == Path.DirectorySeparatorChar);

    private int IndexOf(string path)
    {
        if (repositories.Count == 0)
        {
            return -1;
        }

        string given = Path.Join(Environment.CurrentDirectory, path);
        string asGiven = (Path.IsPathRooted(path) ? path : given).Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar);
        int index = repositories.FindIndex(repository => IsWithin(asGiven, repository.Top));
        return index >= 0 ? index : repositories.FindIndex(repository => IsWithin(source.IdentityOf(path), repository.Top));
    }

    private string PathWithLinksAboveResolved(string path)
    {
        string full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(path));
        if (Path.GetDirectoryName(full) is not string parent)
        {
            return full;
        }

        if (!identities.TryGetValue(parent, out string? identity))
        {
            identity = source.IdentityOf(parent);
            identities[parent] = identity;
        }

        return Path.Join(identity, Path.GetFileName(full));
    }

    // Measured: git's configuration is looked for in HOME before USERPROFILE, and GIT_CONFIG_GLOBAL is not read.
    private string? GlobalExcludesFile(GitRepositoryLocation repository) => GitGlobalExcludesFile.Locate(
        new DiskIgnoreFileSystem(),
        repository.WorkTreeDirectory,
        readEnvironmentVariable("HOME") ?? readEnvironmentVariable("USERPROFILE"),
        readEnvironmentVariable("XDG_CONFIG_HOME"),
        Path.Join(repository.CommonDirectory, "config"),
        rules: Globset.GlobRules.Ripgrep16);
}
