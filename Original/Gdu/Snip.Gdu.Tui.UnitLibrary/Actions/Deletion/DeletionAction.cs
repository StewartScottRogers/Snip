using System.Globalization;
using Snip.Gdu.Analysis;
using Snip.Gdu.Scanner;
using Snip.Gdu.Tui.Actions.Marking;
using Snip.Gdu.Tui.Actions.Trash;
using Snip.Gdu.Tui.Input;
using Snip.Gdu.Tui.Screen;
using Snip.Gdu.Tui.Widgets;

namespace Snip.Gdu.Tui.Actions.Deletion;

/// <summary>
/// Deletes, empties or moves to the trash the marked items, or the selected one when none is marked, after asking, as
/// gdu's <c>handleDelete</c>.
/// </summary>
/// <param name="mode">What it does with the items.</param>
/// <param name="files">The disk.</param>
/// <param name="trashOf">The trash of a run of the UI, which <see cref="DeletionMode.Trash"/> needs.</param>
internal sealed class DeletionAction(DeletionMode mode, IDeletionFiles files, Func<TuiSession, ITrash>? trashOf = null) : IKeyAction
{
    private readonly (string Verb, string Acting) words = WordsFor(mode);

    /// <inheritdoc/>
    public void Run(TuiSession session)
    {
        if (session.Browser.ListsArchive)
        {
            session.ShowError("Deletion is not supported in archives");
            return;
        }

        // The items are settled now: answering yes deletes these, whatever is selected or marked by then.
        IReadOnlyList<DiskItem> items = session.Browser.MarkedOrSelectedItems();
        if (items.Count == 0)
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
            RunEnabled(session, items);
        }
    }

    // One item that is refused keeps all of them from being touched.
    private void RunEnabled(TuiSession session, IReadOnlyList<DiskItem> items)
    {
        ItemDeleter deleter = new(files, session.Options.DeletesInParallel, ChangeFinderOf(session), trashOf?.Invoke(session));
        foreach (DiskItem item in items)
        {
            if (deleter.RefusalOf(item, mode) is string refusal)
            {
                session.ShowError(FailureText(session, item, refusal));
                return;
            }
        }

        if (session.StateOf<DeletionState>().AsksFirst)
        {
            Ask(session, items, deleter);
        }
        else
        {
            Start(session, items, deleter);
        }
    }

    // What this run scanned is as gdu has it: whatever has the name by now is deleted.
    private static Func<DiskItem, string?>? ChangeFinderOf(TuiSession session) =>
        session is { ListsEarlierRun: true, Options.Database: TuiDatabase database } ? new StoredItemCheck(database.Disk).FindChange : null;

    private void Ask(TuiSession session, IReadOnlyList<DiskItem> items, ItemDeleter deleter)
    {
        IReadOnlyList<string> answers = ["no", "yes", "don't ask me again"];
        string question = $"Are you sure you want to {words.Verb} ";
        if (session.Browser.MarkedItems.Count == 0)
        {
            session.Ask($"{question}\"{NameOf(session, items[0])}\"?", answers, Answer);
            return;
        }

        // gdu asks about "1 items" too.
        CellStyle style = TuiTheme.DialogText(session.Theme.QuestionBackground);
        StyledText styled = new StyledText().Append(question, style)
            .Append(items.Count.ToString(CultureInfo.InvariantCulture), style with { IsBold = true }).Append(" items?", style);
        session.OpenDialog(session.Theme.QuestionBackground, [styled], answers, Answer);

        void Answer(int answer)
        {
            if (answer <= 0)
            {
                return;
            }

            session.StateOf<DeletionState>().AsksFirst = answer == 1;
            Start(session, items, deleter);
        }
    }

    private void Start(TuiSession session, IReadOnlyList<DiskItem> items, ItemDeleter deleter)
    {
        DeletionState state = session.StateOf<DeletionState>();
        DeletionProgress progress = new([.. items.Select(item => NameOf(session, item))]);
        DeletionProgressPage page = new(session.Theme, words.Acting, progress);
        IReadOnlyList<Func<DeletionOutcome>> work = [.. items.Select(item => deleter.Prepare(item, mode))];
        StartedDeletion deletion = new(items, work, mode, session.Browser.Top!, session.Options.Database);
        state.Begin(session, progress, deletion);
        session.OpenPage(page);
        session.RunBeside(() => deletion.ChangeDisk(progress), outcomes =>
        {
            deletion.ChangeTree();
            if (session.Options.Database is null)
            {
                Finish(outcomes, null);
            }
            else
            {
                // The page stays, so that no key changes the tree while it is stored.
                session.RunBeside(deletion.StoreTree, storeFailure => Finish(outcomes, storeFailure));
            }
        });

        void Finish(IReadOnlyList<DeletionOutcome> outcomes, string? storeFailure)
        {
            session.ClosePage(page);
            ListAfter(session, items, outcomes, storeFailure);
            state.End();
        }
    }

    // After a failure the item that failed and those never reached stay marked.
    private void ListAfter(TuiSession session, IReadOnlyList<DiskItem> items, IReadOnlyList<DeletionOutcome> outcomes, string? storeFailure)
    {
        string? stale = storeFailure is null ? null : $"The database still lists what is gone, because it was not updated: {storeFailure}";
        if (outcomes[^1].Failure is not string failure)
        {
            session.Browser.MarkedItems.Clear();
            session.Browser.ListAgain();
            ShowFailures(session, stale);
            return;
        }

        int failed = outcomes.Count - 1;
        session.Browser.MarkedItems.ExceptWith(items.Take(failed));
        session.Browser.ListAgain();
        if (failed > 0)
        {
            session.Browser.Move(Movement.First);
        }

        ShowFailures(session, FailureText(session, items[failed], failure), stale);
    }

    private static void ShowFailures(TuiSession session, params IEnumerable<string?> failures)
    {
        string text = string.Join("\n\n", failures.Where(failure => failure is not null));
        if (text.Length > 0)
        {
            session.ShowError(text);
        }
    }

    private string FailureText(TuiSession session, DiskItem item, string reason) => $"Can't {words.Verb} {NameOf(session, item)}: {reason}";

    private static string NameOf(TuiSession session, DiskItem item) => new DiskItemOrder(session.Options.DirectorySeparator).BaseName(item);

    private static (string Verb, string Acting) WordsFor(DeletionMode mode) => mode switch
    {
        DeletionMode.Delete => ("delete", "Deleting"),
        DeletionMode.Empty => ("empty", "Emptying"),
        _ => ("move to trash", "Moving To Trash"),
    };
}
