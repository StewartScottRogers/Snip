using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The query as the actions and the dispatcher see it, and as a finder that an action ends prints it.</summary>
/// <param name="editor">The query.</param>
/// <param name="selection">The cursor and marks.</param>
/// <param name="inputSwitch">Whether the input section is hidden.</param>
/// <param name="exits">Where an action ends the finder.</param>
/// <param name="isSearchPending">Tells whether <c>wait</c> has a search to wait for.</param>
internal sealed class FzfFinderQuery(FzfQueryEditor editor, FzfSelection selection, IFzfInputSwitch inputSwitch, IFzfExitRequests exits, Func<bool> isSearchPending) : IFzfQueryService, IFzfDispatchState, IFzfExitRequests
{
    /// <summary>fzf's <c>maxPatternLength</c>: the runes a round of actions leaves of the query.</summary>
    private const int MostRunes = 1000;

    private int[] seenMarks = [];
    private long marksVersion;

    /// <inheritdoc/>
    public FzfQueryEditor Editor => editor;

    /// <inheritdoc/>
    public FzfSearchInput SearchInput { get; } = new(editor);

    /// <inheritdoc/>
    public string? CurrentItemText => selection.Current?.Item.MatchText;

    /// <inheritdoc/>
    public Rune PressedCharacter { get; set; }

    /// <inheritdoc/>
    public string Query => editor.Text;

    /// <inheritdoc/>
    public long MarksVersion
    {
        get
        {
            int[] marks = [.. selection.Marks.Select(item => item.Index)];
            if (!marks.AsSpan().SequenceEqual(seenMarks))
            {
                seenMarks = marks;
                marksVersion++;
            }

            return marksVersion;
        }
    }

    /// <inheritdoc/>
    public bool IsTrackBlocked => selection.IsTrackBlocked;

    /// <inheritdoc/>
    public bool IsInputHidden => inputSwitch.IsInputHidden;

    /// <inheritdoc/>
    public bool IsSearchPending => isSearchPending();

    /// <inheritdoc/>
    public void UnblockTrack() => selection.UnblockTrack();

    /// <inheritdoc/>
    public void RestoreQuery(string query) => editor.ChangeQuery(query);

    /// <inheritdoc/>
    public void TruncateQuery()
    {
        if (IsInputHidden || editor.Length <= MostRunes)
        {
            return;
        }

        // In fzf only an action that changes the query ends what search(...) set, and this cut is none.
        string? searched = SearchInput.OverrideText;
        int cursor = editor.Cursor;
        editor.ChangeQuery(string.Concat(editor.Text.EnumerateRunes().Take(MostRunes)));
        editor.MoveCursorTo(cursor);
        if (searched is not null)
        {
            SearchInput.Override(searched);
        }
    }

    /// <summary>Ends the finder for an action. fzf prints the query as it is once the round is over, so it is cut first.</summary>
    /// <param name="request">What to print and the exit code.</param>
    public void RequestExit(FzfExitRequest request)
    {
        TruncateQuery();
        exits.RequestExit(request with { Query = editor.Text });
    }

    /// <inheritdoc/>
    public void RequestQuit() => exits.RequestExit(FzfExitRequest.Abort);

    /// <inheritdoc/>
    public void RequestPrintQuery() => RequestExit(FzfExitRequest.PrintQuery(editor.Text));
}
