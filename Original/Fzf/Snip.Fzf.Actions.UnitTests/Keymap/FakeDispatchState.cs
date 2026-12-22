namespace Snip.Fzf.Actions.Keymap;

/// <summary>A query, marks version, wait for a tracked item, hidden input section and pending search the test actions change by hand.</summary>
internal sealed class FakeDispatchState : IFzfDispatchState
{
    public string Query { get; set; } = string.Empty;

    public long MarksVersion { get; set; }

    public bool IsTrackBlocked { get; set; }

    public bool IsInputHidden { get; set; }

    public bool IsSearchPending { get; set; }

    public void UnblockTrack() => IsTrackBlocked = false;

    public void RestoreQuery(string query) => Query = query;
}
