using System.Text;
using Snip.Fzf.Actions.Editing;
using Snip.Fzf.Actions.Keymap;
using Snip.Fzf.Actions.Selection;
using Snip.Fzf.Session.Editing;
using Snip.Fzf.Session.Selection;

namespace Snip.Fzf.Finder.Loop;

/// <summary>The query as the actions and the dispatcher see it.</summary>
/// <param name="editor">The query.</param>
/// <param name="selection">The cursor and marks.</param>
/// <param name="inputSwitch">Whether the input section is hidden.</param>
/// <param name="exits">Where an editing action ends the finder.</param>
/// <param name="isSearchPending">Tells whether <c>wait</c> has a search to wait for.</param>
internal sealed class FzfFinderQuery(FzfQueryEditor editor, FzfSelection selection, IFzfInputSwitch inputSwitch, IFzfExitRequests exits, Func<bool> isSearchPending) : IFzfQueryService, IFzfDispatchState
{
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
    public void RequestQuit() => exits.RequestExit(FzfExitRequest.Abort);

    /// <inheritdoc/>
    public void RequestPrintQuery() => exits.RequestExit(FzfExitRequest.PrintQuery(editor.Text));
}
