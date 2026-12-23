using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>Deletes or empties the selected item, after asking, as gdu's <c>handleDelete</c>.</summary>
/// <param name="mode">What it does with the item.</param>
/// <param name="files">The disk.</param>
internal sealed class DeletionAction(DeletionMode mode, IDeletionFiles files) : IKeyAction
{
    private readonly string verb = mode == DeletionMode.Delete ? "delete" : "empty";
    private readonly string acting = mode == DeletionMode.Delete ? "Deleting" : "Emptying";

    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        // The item is settled now: answering yes deletes this one, whatever is selected by then.
        if (session.Browser.SelectedItem is not DiskItem item)
        {
            return;
        }

        if (session.Options.DeletionIsDisabled)
        {
            session.ShowMessage(" Deletion is disabled!");
        }
        else if (session.Options.DeletionIsDisabledByTimeFilter)
        {
            const string Reason = "Deletion is disabled when a time filter is active.\n\nTo override, set GDU_ALLOW_DELETE_WITH_FILTER=1";
            session.OpenDialog(session.Theme.ErrorBackground, Reason, ["OK"], DeletionDialogs.DoNothing);
        }
        else
        {
            RunEnabled(session, item);
        }
    }

    private void RunEnabled(TuiSession session, DiskItem item)
    {
        ItemDeleter deleter = new(files, session.Options.DeletesInParallel);
        if (deleter.RefusalOf(item, mode) is string refusal)
        {
            ShowFailure(session, item, refusal);
        }
        else if (session.StateOf<DeletionState>().AsksFirst)
        {
            Ask(session, item, deleter);
        }
        else
        {
            Start(session, item, deleter);
        }
    }

    private void Ask(TuiSession session, DiskItem item, ItemDeleter deleter)
    {
        string question = $"Are you sure you want to {verb} \"{NameOf(session, item)}\"?";
        session.Ask(question, ["no", "yes", "don't ask me again"], answer =>
        {
            if (answer <= 0)
            {
                return;
            }

            session.StateOf<DeletionState>().AsksFirst = answer == 1;
            Start(session, item, deleter);
        });
    }

    private void Start(TuiSession session, DiskItem item, ItemDeleter deleter)
    {
        DeletionState state = session.StateOf<DeletionState>();
        DeletionProgressPage page = new(session.Theme, $"{acting} {NameOf(session, item)}...");
        state.Begin(session);
        session.OpenPage(page);
        session.RunBeside(deleter.Prepare(item, mode), outcome =>
        {
            session.ClosePage(page);
            ChangeTree(item, outcome.Changed);
            session.Browser.ListAgain();
            if (outcome.Failure is not null)
            {
                ShowFailure(session, item, outcome.Failure);
            }

            state.End();
        });
    }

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

    private void ShowFailure(TuiSession session, DiskItem item, string reason) =>
        session.ShowError($"Can't {verb} {NameOf(session, item)}: {reason}");

    private static string NameOf(TuiSession session, DiskItem item) => new DiskItemOrder(session.Options.DirectorySeparator).BaseName(item);
}
