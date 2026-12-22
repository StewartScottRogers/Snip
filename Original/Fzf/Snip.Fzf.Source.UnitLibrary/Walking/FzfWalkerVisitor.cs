using Snip.Fzf.Options.Typed.Walker;
using Snip.Ignore;
using Snip.Walk;

namespace Snip.Fzf.Source.Walking;

/// <summary>
/// Chooses which entries under one root fzf lists and which directories it enters: the callback of
/// <c>Reader.readFiles</c> (<c>src/reader.go</c>) and fastwalk's <c>shouldTraverse</c>.
/// </summary>
/// <param name="settings">What is listed and followed.</param>
/// <param name="paths">How paths are written.</param>
/// <param name="skipped">The directories left out.</param>
/// <param name="system">The file system walked.</param>
/// <param name="root">The root, as the walk starts from it.</param>
/// <param name="list">Receives each listed path; called from several threads at once.</param>
internal sealed class FzfWalkerVisitor(
    FzfWalkerSettings settings,
    FzfWalkerPaths paths,
    FzfSkippedDirectories skipped,
    FzfWalkerSystem system,
    string root,
    Action<string> list) : IWalkVisitor
{
    private readonly FzfRootAncestry ancestry = new(system, root);

    /// <summary>Gets a value indicating whether the root exists. fzf walks no further root after one that does not.</summary>
    public bool FoundRoot { get; private set; }

    /// <inheritdoc/>
    public WalkAction VisitEntry(WalkEntry entry)
    {
        if (entry.Depth == 0)
        {
            FoundRoot = true;
            return List(entry.Path, entry.IsDirectory);
        }

        return entry.IsLink ? VisitLink(entry) : List(entry.Path, entry.IsDirectory);
    }

    /// <inheritdoc/>
    public void VisitProblem(WalkProblem problem)
    {
        if (problem.Depth == 0)
        {
            return;
        }

        if (problem.Kind == WalkProblemKind.LinkNotFollowed)
        {
            List(problem.Path, isDirectory: false);
        }
        else if (problem.Kind == WalkProblemKind.LinkLoop && !(problem.LoopAncestorPath == root && ancestry.LeavesOutLinksToRoot))
        {
            List(problem.Path, isDirectory: true);
        }
    }

    /// <inheritdoc/>
    public void VisitIgnoreFileError(IgnoreFileError error)
    {
        // fzf's walker reads no ignore files.
    }

    private WalkAction VisitLink(WalkEntry link)
    {
        if (system.FileSystem.TryFollow(link.FullPath) is not FollowedFile target || !target.Attributes.HasFlag(FileAttributes.Directory))
        {
            return List(link.Path, isDirectory: false);
        }

        if (!settings.Follow || ancestry.IsLeftOut(target.Identity))
        {
            return WalkAction.SkipContents;
        }

        WalkAction action = List(link.Path, isDirectory: true);
        return ancestry.IsOnRootPath(target.Identity) ? WalkAction.SkipContents : action;
    }

    private WalkAction List(string path, bool isDirectory)
    {
        string shown = paths.Shown(path);
        if (shown == ".")
        {
            return WalkAction.Continue;
        }

        return isDirectory ? ListDirectory(shown) : ListFile(shown);
    }

    private WalkAction ListFile(string shown)
    {
        if (settings.Files)
        {
            list(shown);
        }

        return WalkAction.Continue;
    }

    private WalkAction ListDirectory(string shown)
    {
        if (skipped.Contains(shown))
        {
            return WalkAction.SkipContents;
        }

        if (settings.Directories)
        {
            list(shown == paths.Separator.ToString() ? shown : shown + paths.Separator);
        }

        return WalkAction.Continue;
    }
}
