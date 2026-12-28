using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Trash;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deletes, empties and trashes items on the disk as gdu's <c>remove.Deleter</c> does, and refuses what it refuses. Below a scanned
/// root it never goes through a link: one that is the item, or lies in it, is deleted itself. Every entry is asked
/// about (<see cref="SideEffectGate"/>) just before it is changed.
/// </summary>
/// <param name="files">The disk.</param>
/// <param name="inParallel">Whether the subdirectories of a deleted directory go at the same time.</param>
/// <param name="findChange">Says why an item is no longer what the user was shown, just before it is deleted or emptied; <see langword="null"/> does not look.</param>
/// <param name="trash">Where <see cref="DeletionMode.Trash"/> moves items; only that mode needs it.</param>
internal sealed class ItemDeleter(IDeletionFiles files, bool inParallel, Func<DiskItem, string?>? findChange = null, ITrash? trash = null)
{
    private const string NotRegularRefusal = "only regular files can be emptied";
    private const string EscapeReason = "path escapes from parent";
    private const string RelocatedRefusal = "path changed on disk since the scan and now resolves outside the scanned root";

    /// <summary>Says why an item will not be touched, before the user is asked.</summary>
    /// <param name="item">The item.</param>
    /// <param name="mode">What is to be done with it.</param>
    /// <returns>gdu's reason, or <see langword="null"/>.</returns>
    public string? RefusalOf(DiskItem item, DeletionMode mode)
    {
        if (IsArchiveToEmpty(item, mode))
        {
            return DeletionTarget.ArchiveRefusal;
        }

        return IsRootToEmpty(item, mode) ? null : RefusalOfPath(item, mode);
    }

    private string? RefusalOfPath(DiskItem item, DeletionMode mode)
    {
        DeletionTarget? target = DeletionTarget.Of(item, files.IsWindows, out string? refusal);

        // gdu moves to the trash by path, so it looks for a link before the question on Windows too.
        return target is not null && (mode == DeletionMode.Trash || !files.IsWindows) && HasLinkAbove(target) ? RelocatedRefusal : refusal;
    }

    /// <summary>Reads from the tree what the work on the disk needs, so that the work can run beside the UI.</summary>
    /// <param name="item">The item.</param>
    /// <param name="mode">What to do with it.</param>
    /// <returns>The work. It changes the disk only: the tree is the caller's to change.</returns>
    public Func<DeletionOutcome> Prepare(DiskItem item, DeletionMode mode)
    {
        if (mode == DeletionMode.Trash)
        {
            return TrashingOf(item);
        }

        if (mode == DeletionMode.Delete)
        {
            return DeletionOf([item]);
        }

        // gdu empties a directory largest entry first, and stops at the first it cannot delete.
        return item is DiskDirectory directory
            ? DeletionOf(new DiskItemOrder(files.DirectorySeparator).Sort(directory.Children, DiskSortKey.Size, DiskSortOrder.Descending))
            : TruncationOf(item);
    }

    private static bool IsArchiveToEmpty(DiskItem item, DeletionMode mode) =>
        mode == DeletionMode.Empty && item is DiskDirectory { IsOfArchive: true };

    private static bool IsRootToEmpty(DiskItem item, DeletionMode mode) =>
        mode == DeletionMode.Empty && item is DiskDirectory && DeletionTarget.IsRoot(item);

    private Func<DeletionOutcome> DeletionOf(IReadOnlyList<DiskItem> items)
    {
        List<(DiskItem Item, DeletionTarget? Target, string? Refusal)> targets =
            [.. items.Select(item => (item, DeletionTarget.Of(item, files.IsWindows, out string? refusal), refusal))];
        return () =>
        {
            List<DiskItem> deleted = [];
            foreach ((DiskItem item, DeletionTarget? target, string? refusal) in targets)
            {
                string? failure = target is null ? refusal : Delete(item, target);
                if (failure is not null)
                {
                    return new DeletionOutcome(deleted, failure);
                }

                deleted.Add(item);
            }

            return new DeletionOutcome(deleted, null);
        };
    }

    // The trash moves the item by its path, so all that can be done is to look at the way there just before.
    private Func<DeletionOutcome> TrashingOf(DiskItem item)
    {
        DeletionTarget? target = DeletionTarget.Of(item, files.IsWindows, out string? refusal);
        return () =>
        {
            TrashResult result = target is null ? TrashResult.Failed(refusal!) : Trash(item, target);
            return new DeletionOutcome(result.Moved ? [item] : [], result.Failure);
        };
    }

    private TrashResult Trash(DiskItem item, DeletionTarget target)
    {
        string? failure = (HasLinkAbove(target) ? RelocatedRefusal : null) ?? findChange?.Invoke(item);
        return failure is null ? trash!.Move(PathOf(target, target.Names.Count), item.Name) : TrashResult.Failed(failure);
    }

    private Func<DeletionOutcome> TruncationOf(DiskItem file)
    {
        DeletionTarget? target = DeletionTarget.Of(file, files.IsWindows, out string? refusal);
        return () =>
        {
            string? failure = target is null ? refusal : Truncate(file, target);
            return new DeletionOutcome(failure is null ? [file] : [], failure);
        };
    }

    private string? Delete(DiskItem item, DeletionTarget target)
    {
        if (FailureBefore(item, target, "RemoveAll") is string failure)
        {
            return failure;
        }

        string path = PathOf(target, target.Names.Count);
        return (inParallel ? DeleteSubdirectories(target, path) : null) ?? Failure("RemoveAll", target.Names, DeleteWithContents(path));
    }

    // The tree's subdirectories at once; the rest, and whatever came since the scan, goes afterwards.
    private string? DeleteSubdirectories(DeletionTarget target, string path)
    {
        if (files.KindOf(path) != DiskEntryKind.Directory)
        {
            return null;
        }

        string?[] failures = new string?[target.Subdirectories.Count];
        ParallelOptions limit = new() { MaxDegreeOfParallelism = 3 * Environment.ProcessorCount };
        Parallel.For(0, failures.Length, limit, index =>
        {
            string name = target.Subdirectories[index];
            failures[index] = DeletionTarget.IsEntryName(name, files.IsWindows)
                ? Failure("RemoveAll", [.. target.Names, name], DeleteWithContents(Join(path, name)))
                : DeletionTarget.NameRefusal;
        });
        return Array.Find(failures, failure => failure is not null);
    }

    // As Go's RemoveAll: what cannot be deleted does not stop the rest, and the first reason is the one given.
    // Not recursive, since a tree can be deeper than the stack.
    private string? DeleteWithContents(string top)
    {
        string? firstFailure = null;
        string? lastFailure = null;
        Stack<(string Path, bool IsListed)> pending = new([(top, false)]);
        while (pending.TryPop(out (string Path, bool IsListed) entry))
        {
            DiskEntryKind kind = files.KindOf(entry.Path);
            lastFailure = kind == DiskEntryKind.Directory && !entry.IsListed
                ? PushContents(pending, entry.Path)
                : DeleteEntry(entry.Path, kind);
            firstFailure ??= lastFailure;
        }

        // The top goes last: once it is gone, nothing failed that matters.
        return lastFailure is null ? null : firstFailure;
    }

    // Its entries go before the directory itself, which waits below them.
    private string? PushContents(Stack<(string Path, bool IsListed)> pending, string directory)
    {
        pending.Push((directory, true));
        IReadOnlyList<string> names = files.ListNames(directory, out string? failure);
        foreach (string name in names)
        {
            pending.Push((Join(directory, name), false));
        }

        return failure;
    }

    private string? DeleteEntry(string path, DiskEntryKind kind) =>
        kind == DiskEntryKind.Missing ? null : SideEffectGate.FindFileWriteRefusal(path) ?? files.DeleteEntry(path, kind == DiskEntryKind.Directory);

    private string? Truncate(DiskItem item, DeletionTarget target)
    {
        if (FailureBefore(item, target, "statat") is string failure)
        {
            return failure;
        }

        string path = PathOf(target, target.Names.Count);
        return files.KindOf(path) switch
        {
            DiskEntryKind.Missing => Failure("statat", target.Names, MissingReason(IsParentThere(target))),
            DiskEntryKind.File => Failure("statat", target.Names, files.LookAt(path)) ?? Failure("openat", target.Names, SideEffectGate.FindFileWriteRefusal(path) ?? files.Truncate(path)),
            _ => NotRegularRefusal,
        };
    }

    private bool IsParentThere(DeletionTarget target) => files.KindOf(PathOf(target, target.Names.Count - 1)) != DiskEntryKind.Missing;

    private string? FailureBefore(DiskItem item, DeletionTarget target, string operation) => FailureAbove(target, operation) ?? findChange?.Invoke(item);

    private string? FailureAbove(DeletionTarget target, string operation)
    {
        if (files.KindOf(target.Root) == DiskEntryKind.Missing)
        {
            return $"open {target.Root}: {MissingReason(isParentThere: true)}";
        }

        if (!HasLinkAbove(target))
        {
            return null;
        }

        return files.IsWindows ? Failure(operation, target.Names, EscapeReason) : RelocatedRefusal;
    }

    // A directory of the scan that is a link by now would lead the deletion somewhere the user never saw.
    private bool HasLinkAbove(DeletionTarget target) =>
        Enumerable.Range(1, target.Names.Count - 1).Any(count => files.KindOf(PathOf(target, count)) == DiskEntryKind.Link);

    private string MissingReason(bool isParentThere) => files.IsWindows
        ? $"The system cannot find the {(isParentThere ? "file" : "path")} specified."
        : "no such file or directory";

    private string? Failure(string operation, IReadOnlyList<string> names, string? reason) =>
        reason is null ? null : $"{operation} {string.Join(files.DirectorySeparator, names)}: {reason}";

    private string PathOf(DeletionTarget target, int nameCount) => target.Names.Take(nameCount).Aggregate(target.Root, Join);

    private string Join(string directory, string name) =>
        directory.EndsWith(files.DirectorySeparator) ? directory + name : directory + files.DirectorySeparator + name;
}
