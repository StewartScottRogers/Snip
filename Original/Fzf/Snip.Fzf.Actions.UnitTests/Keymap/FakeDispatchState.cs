namespace Snip.Fzf.Actions.Keymap;

/// <summary>A query and marks version the test actions change by hand.</summary>
internal sealed class FakeDispatchState : IFzfDispatchState
{
    public string Query { get; set; } = string.Empty;

    public long MarksVersion { get; set; }
}
