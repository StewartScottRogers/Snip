// Altered C# port of duff 0.5.2 src/duffdriver.c stat_path, process_directory, process_path
// and process_args, and src/duffutil.c kill_trailing_slashes
// (Copyright (c) 2005 Camilla Berglund, zlib/libpng licence); not the original software.
using Snip.Duff.Grouping;

namespace Snip.Duff;

/// <summary>
/// Turns duff's operands, or the names read from stdin, into the regular files it compares,
/// walking directories with <c>-r</c> and warning (unless <c>-q</c>) about what it skips.
/// </summary>
/// <param name="options">duff's options.</param>
/// <param name="fileSystem">Where paths are examined and directories listed.</param>
/// <param name="messages">Receives the warnings.</param>
/// <param name="isWindows">Whether <c>C:/</c> and <c>C:</c> mean what they do on Windows: a drive's root, and its current directory.</param>
/// <param name="writesBytes">Whether standard output takes the bytes of a name that is not UTF-8; without that such a file is left out.</param>
/// <param name="cancellation">Stops the collecting before the next path.</param>
internal sealed class DuffPathCollector(DuffOptions options, IDuffFileSystem fileSystem, DuffMessageWriter messages, bool isWindows, bool writesBytes, CancellationToken cancellation = default)
{
    private static readonly Dictionary<DuffPathKind, string> SkippedKinds = new()
    {
        [DuffPathKind.SymbolicLink] = "a symbolic link",
        [DuffPathKind.NamedPipe] = "a named pipe",
        [DuffPathKind.BlockDevice] = "a block device",
        [DuffPathKind.CharacterDevice] = "a character device",
        [DuffPathKind.Directory] = "a directory",
        [DuffPathKind.Socket] = "a socket",
    };

    private readonly HashSet<DuffFileIdentity> recordedDirectories = [];
    private readonly List<DuffFileEntry> entries = [];

    /// <summary>Collects the regular files under <paramref name="paths"/>, in the order duff meets them.</summary>
    /// <exception cref="DuffFatalException">A path has a file type duff does not know.</exception>
    /// <exception cref="OperationCanceledException">The run was cancelled.</exception>
    public IReadOnlyList<DuffFileEntry> Collect(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            ProcessPath(KillTrailingSlashes(path, isWindows), 0);
        }

        return entries;
    }

    /// <summary>
    /// duffutil.c <c>kill_trailing_slashes</c>: removes trailing slashes, keeping a lone leading one, and on Windows the
    /// one after a drive's colon, without which the path is that drive's current directory.
    /// </summary>
    public static string KillTrailingSlashes(string path, bool isWindows)
    {
        while (path.Length > 1 && path[^1] == '/' && !(isWindows && path[^2] == ':'))
        {
            path = path[..^1];
        }

        return path;
    }

    private void ProcessPath(string path, int depth)
    {
        cancellation.ThrowIfCancellationRequested();
        DuffPathStatus? status = StatPath(path, depth);
        if (status is null)
        {
            return;
        }

        if (status.Kind == DuffPathKind.Regular)
        {
            entries.Add(new DuffFileEntry(path, status.Size, status.Identity));
        }
        else if (status.Kind == DuffPathKind.Directory && options.Recursive)
        {
            ProcessDirectory(path, status, depth + 1);
        }
        else if (!options.Quiet)
        {
            WarnSkipped(path, status.Kind);
        }
    }

    // Before the disk is asked about it: nothing is read that cannot be named in the report (ADR-0447, ADR-0467).
    private bool IsLeftOut(string path, int depth)
    {
        string? reason = UncertainName.Describe(path, isGiven: depth == 0, isWindows, writesBytes);
        if (reason is not null && !options.Quiet)
        {
            messages.Warn($"{reason}; skipping");
        }

        return reason is not null;
    }

    private void WarnSkipped(string path, DuffPathKind kind)
    {
        if (!SkippedKinds.TryGetValue(kind, out string? description))
        {
            throw new DuffFatalException("This cannot happen");
        }

        messages.Warn($"{path} is {description}; skipping");
    }

    // stat_path: a link is followed only under -L, or -H for a path given at depth 0, and a
    // followed link that leads to a directory is skipped without a word.
    private DuffPathStatus? StatPath(string path, int depth)
    {
        if (path.Length == 0 || IsLeftOut(path, depth))
        {
            return null;
        }

        DuffPathStatus? status = TryGetStatus(path, followLink: false);
        if (status is null || status.Kind != DuffPathKind.SymbolicLink)
        {
            return status;
        }

        return FollowsLinks(depth) ? FollowLink(path) : null;
    }

    private DuffPathStatus? FollowLink(string path)
    {
        DuffPathStatus? target = TryGetStatus(path, followLink: true);
        return target?.Kind == DuffPathKind.Directory ? null : target;
    }

    private bool FollowsLinks(int depth) =>
        options.SymlinkMode == DuffSymlinkMode.All || (depth == 0 && options.SymlinkMode == DuffSymlinkMode.Arguments);

    private DuffPathStatus? TryGetStatus(string path, bool followLink)
    {
        try
        {
            return fileSystem.GetStatus(path, followLink);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            WarnFailure(path, exception);
            return null;
        }
    }

    private void ProcessDirectory(string path, DuffPathStatus status, int depth)
    {
        if (status.Identity is DuffFileIdentity identity && !recordedDirectories.Add(identity))
        {
            return;
        }

        IReadOnlyList<string> names;
        try
        {
            names = fileSystem.ListNames(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            WarnFailure(path, exception);
            return;
        }

        // A slash after a bare C: would name the drive's root instead of the directory just listed.
        string separator = isWindows && path.EndsWith(':') ? string.Empty : "/";
        foreach (string name in names.Where(IsListed))
        {
            ProcessPath($"{path}{separator}{name}", depth);
        }
    }

    private bool IsListed(string name) =>
        !name.StartsWith('.') || (options.AllFiles && name is not "." and not "..");

    private void WarnFailure(string path, Exception exception)
    {
        if (!options.Quiet)
        {
            messages.Warn($"{path}: {DuffErrorText.Describe(exception)}");
        }
    }
}
