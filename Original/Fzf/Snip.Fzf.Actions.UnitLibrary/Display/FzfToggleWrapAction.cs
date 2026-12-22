namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-wrap</c>: wraps long lines, or stops, which also ends wrapping by word (measured from <c>--wrap=word</c>: off, then by character).</summary>
internal sealed class FzfToggleWrapAction() : FzfDisplayAction<IFzfDisplaySettings>("toggle-wrap")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings)
    {
        settings.IsWrapped = !settings.IsWrapped;
        settings.IsWrappedByWord = settings.IsWrapped && settings.IsWrappedByWord;
    }
}
