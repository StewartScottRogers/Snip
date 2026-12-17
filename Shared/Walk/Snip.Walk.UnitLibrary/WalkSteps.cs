using Snip.Ignore;

namespace Snip.Walk;

/// <summary>The two steps every walk is made of: visit one candidate, and list one directory. Threads share an instance.</summary>
internal sealed class WalkSteps(
    WalkOptions options, IWalkFileSystem fileSystem, IIgnoreFileSystem ignoreFileSystem, string workingDirectory, IWalkVisitor visitor, CancellationToken cancellation)
{
    private volatile bool _isStopped;

    /// <summary>Whether the visitor or the caller asked the walk to stop, or a step failed.</summary>
    public bool IsStopped => _isStopped || cancellation.IsCancellationRequested;

    /// <summary>Makes every thread stop after the entry it is visiting.</summary>
    public void Stop() => _isStopped = true;

    /// <summary>Visits the candidate unless it is skipped, and returns the directory to list when the walk goes into it.</summary>
    public WalkedDirectory? Visit(WalkCandidate candidate)
    {
        ExaminedEntry? examined = Examine(candidate);
        return examined is not null && !IsIgnored(candidate, examined.Entry) && ShowAndEnter(examined.Entry) && IsReachable(examined, candidate.Parent)
            ? new WalkedDirectory(examined.Entry, candidate.Parent, examined.Identity, OpenIgnore(examined.Entry, candidate.Parent))
            : null;
    }

    /// <summary>Shows the visitor the entry, unless it is above the minimum depth, and tells whether it is a directory to go into.</summary>
    private bool ShowAndEnter(WalkEntry entry)
    {
        WalkAction action = entry.Depth < options.MinimumDepth ? WalkAction.Continue : visitor.VisitEntry(entry);
        if (action == WalkAction.Stop)
        {
            Stop();
        }

        return action == WalkAction.Continue && entry.IsDirectory;
    }

    /// <summary>The directory's entries, in <see cref="WalkOptions.NameOrder"/> when there is one.</summary>
    public List<WalkCandidate> List(WalkedDirectory directory)
    {
        List<DirectoryItem> items = [];
        Attempt(directory.Entry.Path, directory.Entry.Depth, WalkProblemKind.Unreadable, () =>
        {
            items.AddRange(fileSystem.List(directory.Entry.FullPath));
            return true;
        });
        if (options.NameOrder is IComparer<string> order)
        {
            items.Sort((left, right) => order.Compare(left.Name, right.Name));
        }

        return items.ConvertAll(item => new WalkCandidate(Path.Join(directory.Entry.Path, item.Name), item, directory));
    }

    /// <summary>Describes the candidate, following it when it is a link to follow; null after a problem.</summary>
    private ExaminedEntry? Examine(WalkCandidate candidate)
    {
        string fullPath = FullPathOf(candidate);
        return (candidate.Listed ?? DescribeRoot(candidate.Path, fullPath)) switch
        {
            null => null,
            DirectoryItem item when IsToFollow(item, candidate.Parent) => Follow(candidate, item, fullPath),
            DirectoryItem item => WithoutFollowing(candidate, item, fullPath),
        };
    }

    private DirectoryItem? DescribeRoot(string path, string fullPath) =>
        Attempt(path, 0, WalkProblemKind.Unreadable, () => fileSystem.Describe(fullPath));

    private bool IsToFollow(DirectoryItem item, WalkedDirectory? parent) => item.IsLink && (options.FollowLinks || parent is null);

    private string FullPathOf(WalkCandidate candidate) => candidate.Parent is WalkedDirectory parent
        ? Path.Join(parent.Entry.FullPath, candidate.Listed.GetValueOrDefault().Name)
        : Path.GetFullPath(candidate.Path, workingDirectory);

    private ExaminedEntry WithoutFollowing(WalkCandidate candidate, DirectoryItem item, string fullPath)
    {
        bool isDirectory = !item.IsLink && item.Attributes.HasFlag(FileAttributes.Directory);
        WalkEntry entry = new(candidate.Path, fullPath, item.Name, candidate.Depth, item.Attributes, isDirectory, item.IsLink);
        return new ExaminedEntry(entry, new Lazy<FileIdentity>(() => fileSystem.Follow(fullPath).Identity));
    }

    private ExaminedEntry? Follow(WalkCandidate candidate, DirectoryItem item, string fullPath)
    {
        (FollowedFile Target, WalkedDirectory? Ancestor)? followed = Attempt(candidate.Path, candidate.Depth, WalkProblemKind.LinkNotFollowed, () =>
        {
            FollowedFile target = fileSystem.Follow(fullPath);
            return (target, target.Attributes.HasFlag(FileAttributes.Directory) ? candidate.Parent?.FindInChain(target.Identity) : null);
        });
        if (followed is not (FollowedFile found, var ancestor))
        {
            return null;
        }

        if (ancestor is not null)
        {
            visitor.VisitProblem(new WalkProblem(candidate.Path, candidate.Depth, WalkProblemKind.LinkLoop, null, ancestor.Entry.Path));
            return null;
        }

        bool isDirectory = found.Attributes.HasFlag(FileAttributes.Directory);
        WalkEntry entry = new(candidate.Path, fullPath, item.Name, candidate.Depth, found.Attributes, isDirectory, IsLink: true);
        return new ExaminedEntry(entry, new Lazy<FileIdentity>(found.Identity));
    }

    private static bool IsIgnored(WalkCandidate candidate, WalkEntry entry) =>
        candidate.Parent?.Ignore is IgnoreDirectory ignore && ignore.IsSkipped(entry.Name, entry.IsDirectory, HasHiddenAttribute(entry));

    private static bool HasHiddenAttribute(WalkEntry entry) => entry.Attributes.HasFlag(FileAttributes.Hidden);

    /// <summary>Whether the depth limit and the file-system boundary let the walk go into the directory.</summary>
    private bool IsReachable(ExaminedEntry examined, WalkedDirectory? parent)
    {
        (WalkEntry directory, Lazy<FileIdentity> identity) = examined;
        if (options.StayOnFileSystem
            && Attempt(directory.Path, directory.Depth, WalkProblemKind.Unreadable, () => identity.Value.FileSystem == (parent?.RootFileSystem ?? identity.Value.FileSystem)) != true)
        {
            return false;
        }

        if (directory.Depth < (options.MaximumDepth ?? int.MaxValue))
        {
            return true;
        }

        // ripgrep's parallel walk opens a directory at the limit and reports one it cannot; its sorted walk does not.
        if (options.NameOrder is null)
        {
            Attempt(directory.Path, directory.Depth, WalkProblemKind.Unreadable, () => fileSystem.List(directory.FullPath).Any());
        }

        return false;
    }

    private IgnoreDirectory? OpenIgnore(WalkEntry directory, WalkedDirectory? parent)
    {
        if (options.Ignore is not IgnoreOptions ignoreOptions)
        {
            return null;
        }

        IgnoreDirectory opened = parent?.Ignore is IgnoreDirectory outer
            ? outer.OpenChild(directory.Name)
            : IgnoreDirectory.OpenRoot(ignoreOptions, ignoreFileSystem, workingDirectory, directory.Path);
        foreach (IgnoreFileError error in opened.Errors)
        {
            visitor.VisitIgnoreFileError(error);
        }

        return opened;
    }

    /// <summary>The answer to a file-system question, or null after telling the visitor why there is none.</summary>
    private T? Attempt<T>(string path, int depth, WalkProblemKind kind, Func<T> question)
        where T : struct
    {
        try
        {
            return question();
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            visitor.VisitProblem(new WalkProblem(path, depth, kind, exception, null));
            return null;
        }
    }
}
