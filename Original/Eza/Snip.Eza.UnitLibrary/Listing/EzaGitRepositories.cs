using Snip.Eza.Git.Configuration;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Eza.Git.Repos;
using Snip.Eza.Git.Status;
using Snip.UnixPaths;

namespace Snip.Eza.Listing;

/// <summary>
/// The repositories one run reads for <c>--git</c>, <c>--git-ignore</c> and <c>--git-repos</c>. Measured on eza 0.23.5: only
/// the repositories the FILE arguments are in are read, in the order given, so a repository met further down a tree or
/// recursion has no status, and an argument one already read answers for adds none. A repository answers for every path that starts
/// with the argument it was read for, as both were typed, and for every path that leads into its working tree.
/// </summary>
/// <remarks>
/// An entry's status is that of the path it leads to with its links followed, so a link shows its target's: a file's own, and for a
/// directory only what git has for the directory itself, such as a submodule's. A link that leads nowhere is looked up by its own
/// path, unless another link or a <c>..</c> stands in that, and on Windows only when it was given in full. As an argument it finds
/// a repository on Windows alone. The two builds differ on a repository reached through a link: the Linux build
/// follows it, while the Windows build takes the link as the repository's top and so shows <c>--</c> for every entry. The directories
/// above a working tree, such as the <c>..</c> of its top, take the top's own status. A repository that cannot be read shows
/// <c>--</c> for every entry and ignores nothing.
/// </remarks>
/// <param name="readEnvironmentVariable">Reads the variables that say where git's own configuration is.</param>
/// <param name="windows">Whether paths are matched as eza's Windows build matches them.</param>
internal sealed class EzaGitRepositories(Func<string, string?> readEnvironmentVariable, bool windows)
{
    private readonly List<(string[] Argument, string Top, GitRepositoryStatus? Status)> repositories = [];
    private readonly EzaRealPaths realPaths = new(windows);
    private readonly GitUserFileSearch userFiles = new(readEnvironmentVariable, windows, readsGitVariables: true);
    private readonly StringComparison pathComparison = windows ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;

    /// <summary>Reads the repository a FILE argument is in, when it is in one not yet read.</summary>
    /// <param name="path">The argument.</param>
    public void Add(string path)
    {
        EzaRealPath real = realPaths.Of(path);
        if (IndexOf(path, real) >= 0 || LeadsToNoRepository(real))
        {
            return;
        }

        string start = Path.GetFullPath(windows ? path : real.Path);
        if (EzaGitRepositoryDiscovery.Find(start, userFiles.WithoutExcludes) is { } location)
        {
            repositories.Add((Components(path), location.WorkTreeDirectory, OpenOrNull(location, userFiles.For(location))));
        }
    }

    /// <summary>Returns whether a path is in a repository read.</summary>
    /// <param name="path">The path, as the listing reached it.</param>
    /// <returns><see langword="true"/> when one holds it.</returns>
    public bool Hold(string path) => IndexOf(path, realPaths.Of(path)) >= 0;

    /// <summary>Returns the status of an entry.</summary>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <param name="isDirectory">Whether it is a directory itself, not a link to one.</param>
    /// <returns>The status; <c>--</c> when no repository read holds it.</returns>
    public GitStatus StatusOf(string path, bool isDirectory)
    {
        if (repositories.Count == 0)
        {
            return GitStatus.Unmodified;
        }

        EzaRealPath real = realPaths.Of(path);
        int index = IndexOf(path, real);
        real = real with { Path = WithReadableName(real.Path) };
        if (IsOutOfReach(real.Path) || index < 0 || repositories[index].Status is not { } status)
        {
            return GitStatus.Unmodified;
        }

        return real.IsBroken ? StatusOfBroken(WithReadableName(path), status) : StatusOfFound(real, isDirectory, repositories[index].Top, status);
    }

    /// <summary>Returns whether <c>--git-ignore</c> leaves an entry out.</summary>
    /// <param name="path">The entry's path, as the listing reached it.</param>
    /// <param name="isDirectory">Whether it is a directory itself, not a link to one.</param>
    /// <returns><see langword="true"/> when its status is <c>-I</c>.</returns>
    public bool IsIgnored(string path, bool isDirectory) => StatusOf(path, isDirectory).Unstaged == GitStatusCode.Ignored;

    /// <summary>Returns whether a FILE argument gives the run the <c>--git-repos</c> column.</summary>
    /// <param name="path">The argument.</param>
    /// <returns><see langword="true"/> when it is a repository or holds one.</returns>
    public bool ShowRepositoriesFor(string path) => !IsOutOfReach(PathFiles.FullPath(path)) && EzaGitRepositoryDiscovery.IsOrHoldsRepository(path, userFiles.WithoutExcludes);

    /// <summary>Returns the <c>--git-repos</c> summary of a directory.</summary>
    /// <param name="directory">The directory's path.</param>
    /// <param name="readsState">Whether the state is shown; without it only the branch is read, which needs neither index nor working tree.</param>
    /// <returns>The summary; that of no repository when the repository cannot be read.</returns>
    public GitRepositorySummary SummaryOf(string directory, bool readsState)
    {
        if (IsOutOfReach(PathFiles.FullPath(directory)) || GitRepositorySummaryReader.Locate(directory) is not { } location)
        {
            return GitRepositorySummary.NotRepository;
        }

        return readsState
            ? GitRepositorySummaryReader.Read(location, userFiles.For(location))
            : GitRepositorySummaryReader.ReadBranchAlone(location, userFiles.WithoutExcludes);
    }

    private bool LeadsToNoRepository(EzaRealPath argument) => (argument.IsBroken && !windows) || IsOutOfReach(argument.Path);

    // The git library reads files through .NET, which would reach the repository of the directory named with U+FFFD.
    private bool IsOutOfReach(string path) => !windows && PathBytes.HasByteOutsideUtf8(path);

    // The library also knows such a file by U+FFFD, so its own name is given that way.
    private string WithReadableName(string path)
    {
        int name = path.LastIndexOfAny([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar]) + 1;
        return IsOutOfReach(path[..name]) ? path : path[..name] + EzaPathText.Shown(path[name..], windows);
    }

    // What the git library throws for an index, object, HEAD or ref that is missing or malformed.
    private static GitRepositoryStatus? OpenOrNull(GitRepositoryLocation location, GitUserFiles files)
    {
        try
        {
            return GitRepositoryStatus.Open(location, files);
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return null;
        }
    }

    // The names of a path as typed: "./a", "a" and "/a" differ, while "a/", "a/." and "a" do not.
    private static string[] Components(string path) =>
        [.. path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Where((name, index) => index == 0 || name is not ("" or "."))];

    private GitStatus StatusOfBroken(string path, GitRepositoryStatus status)
    {
        if (windows && !Path.IsPathRooted(path))
        {
            return GitStatus.Unmodified;
        }

        string directory = Path.GetDirectoryName(path)!;
        return realPaths.IsReal(directory)
            ? status.StatusOf(Path.Join(realPaths.Of(directory).Path, Path.GetFileName(path)), isDirectory: false)
            : GitStatus.Unmodified;
    }

    private GitStatus StatusOfFound(EzaRealPath real, bool isDirectory, string top, GitRepositoryStatus status)
    {
        if (real.EndsInLink && !isDirectory && Directory.Exists(real.Path))
        {
            return status.StatusOfLinkedDirectory(real.Path);
        }

        return IsWithin(top, real.Path) ? status.StatusOf(top, isDirectory: true) : status.StatusOf(real.Path, isDirectory);
    }

    private bool IsWithin(string path, string directory) =>
        path.StartsWith(directory, pathComparison)
        && (path.Length == directory.Length || Path.EndsInDirectorySeparator(directory) || path[directory.Length] == Path.DirectorySeparatorChar);

    private int IndexOf(string path, EzaRealPath real)
    {
        string[] names = Components(path);
        return repositories.FindIndex(repository =>
            (!real.IsBroken && IsWithin(real.Path, repository.Top)) || names.AsSpan().StartsWith(repository.Argument));
    }
}
