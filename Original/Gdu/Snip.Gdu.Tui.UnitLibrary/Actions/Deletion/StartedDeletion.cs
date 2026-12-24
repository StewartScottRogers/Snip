using System.Collections.Concurrent;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>A deletion under way: the work on the disk, then the tree and the database made to follow it, also when the UI ends first.</summary>
/// <param name="items">The items, in the order they are deleted; at least one.</param>
/// <param name="work">The work on each.</param>
/// <param name="mode">What is done with them.</param>
/// <param name="top">The top of the tree that holds them.</param>
/// <param name="database">Where that tree is stored, or <see langword="null"/>.</param>
internal sealed class StartedDeletion(IReadOnlyList<DiskItem> items, IReadOnlyList<Func<DeletionOutcome>> work, DeletionMode mode, DiskItem top, TuiDatabase? database)
{
    private readonly ConcurrentQueue<DeletionOutcome> outcomes = new();
    private bool isTreeChanged;

    /// <summary>Works on the disk beside the UI. The items after one that fails are left alone, as gdu does.</summary>
    /// <param name="progress">Told of each item that is done.</param>
    /// <returns>The outcome of each item worked on.</returns>
    public IReadOnlyList<DeletionOutcome> ChangeDisk(DeletionProgress progress)
    {
        foreach (Func<DeletionOutcome> workOnItem in work)
        {
            DeletionOutcome outcome = workOnItem();
            outcomes.Enqueue(outcome);
            if (outcome.Failure is not null)
            {
                break;
            }

            progress.FinishItem();
        }

        return [.. outcomes];
    }

    /// <summary>Takes what is deleted by now out of the tree, on the UI's thread; does so once only.</summary>
    public void ChangeTree()
    {
        if (isTreeChanged)
        {
            return;
        }

        isTreeChanged = true;
        foreach ((int index, DeletionOutcome outcome) in outcomes.Index())
        {
            ChangeTree(items[index], outcome.Changed);
        }
    }

    /// <summary>Stores the changed tree, when anything was deleted and there is a database.</summary>
    /// <returns>Why it could not be stored, or <see langword="null"/>.</returns>
    public string? StoreTree() => database is not null && outcomes.Any(outcome => outcome.Changed.Count > 0) ? database.StoreChanges(top) : null;

    private void ChangeTree(DiskItem item, IReadOnlyList<DiskItem> changed)
    {
        foreach (DiskItem gone in changed)
        {
            if (mode == DeletionMode.Empty && gone == item)
            {
                item.Parent!.ReplaceWithEmptyFile((DiskFile)item);
            }
            else
            {
                gone.Parent!.Remove(gone);
            }
        }
    }
}
