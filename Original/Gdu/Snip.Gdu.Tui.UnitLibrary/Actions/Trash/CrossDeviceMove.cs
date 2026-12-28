using Snip.UnixPaths;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>
/// Moves an entry to another file system as gdu does: copies all of it, never through a link, and removes the original only
/// once the whole copy is there. A copy that fails is removed again, and nothing but what this move made.
/// </summary>
/// <param name="files">The disk.</param>
internal sealed class CrossDeviceMove(ITrashFiles files)
{
    private const int InvalidArgument = 22;
    private const int Exists = 17;

    private bool hasMadeCopy;

    /// <summary>Moves it.</summary>
    /// <param name="from">The entry.</param>
    /// <param name="to">Where it goes.</param>
    /// <returns>Why it was not moved, and whether that is because something is at <paramref name="to"/> already.</returns>
    public (string? Failure, bool IsTaken) Move(string from, string to)
    {
        // gdu would go on to remove what took the name; Snip leaves it and takes another name.
        if (files.Look(to, out _) == 0)
        {
            return (files.Reason(Exists), true);
        }

        // The copy would be copied into itself until the disk is full.
        if (to.StartsWith(from.TrimEnd('/') + "/", StringComparison.Ordinal))
        {
            return ($"rename {from} {to}: {files.Reason(InvalidArgument)}", false);
        }

        hasMadeCopy = false;
        string? failure = Copy(from, to);
        if (failure is null)
        {
            return (RemoveTree(from), false);
        }

        if (hasMadeCopy)
        {
            _ = RemoveTree(to);
        }

        return (failure, false);
    }

    // Depth first in the names' order, without recursion, since a tree can be deeper than the stack.
    private string? Copy(string source, string destination)
    {
        Stack<(string From, string To)> pending = new([(source, destination)]);
        while (pending.TryPop(out (string From, string To) next))
        {
            if (CopyEntry(next.From, next.To, pending) is string failure)
            {
                return failure;
            }

            hasMadeCopy = true;
        }

        return null;
    }

    private string? CopyEntry(string from, string to, Stack<(string From, string To)> pending)
    {
        int error = files.Look(from, out TrashEntry entry);
        if (error != 0)
        {
            return Failure("lstat", from, error);
        }

        return entry.Type switch
        {
            TrashEntryType.Directory => CopyDirectory(from, to, entry.Permissions, pending),
            TrashEntryType.Link => Failure("symlink", to, files.CopyLink(from, to)),
            TrashEntryType.File => Failure("copy", from, files.CopyFile(from, to, entry.Permissions)),
            _ => $"unsupported file type {entry.TypeText}: {from}",
        };
    }

    private string? CopyDirectory(string from, string to, int permissions, Stack<(string From, string To)> pending)
    {
        int error = files.MakeDirectory(to, permissions);
        if (error != 0)
        {
            return Failure("mkdir", to, error);
        }

        hasMadeCopy = true;
        error = files.ListNames(from, out IReadOnlyList<string> names);
        foreach (string name in names.OrderDescending(Comparer<string>.Create(PathBytes.Compare)))
        {
            pending.Push(($"{from}/{name}", $"{to}/{name}"));
        }

        return Failure("open", from, error);
    }

    // As Go's RemoveAll, but it stops at the first that stays. No link is followed.
    private string? RemoveTree(string top)
    {
        Stack<(string Path, bool IsListed)> pending = new([(top, false)]);
        while (pending.TryPop(out (string Path, bool IsListed) next))
        {
            int error = RemoveOrList(next.Path, next.IsListed, pending);
            if (error != 0)
            {
                return Failure("unlinkat", next.Path, error);
            }
        }

        return null;
    }

    // A directory not listed yet waits below its entries, which go first.
    private int RemoveOrList(string path, bool isListed, Stack<(string Path, bool IsListed)> pending)
    {
        int error = files.Look(path, out TrashEntry entry);
        if (error != 0)
        {
            return error;
        }

        bool isDirectory = entry.Type == TrashEntryType.Directory;
        if (!isDirectory || isListed)
        {
            return files.Remove(path, isDirectory);
        }

        pending.Push((path, true));
        error = files.ListNames(path, out IReadOnlyList<string> names);
        foreach (string name in names)
        {
            pending.Push(($"{path}/{name}", false));
        }

        return error;
    }

    private string? Failure(string operation, string path, int error) => error == 0 ? null : $"{operation} {path}: {files.Reason(error)}";
}
