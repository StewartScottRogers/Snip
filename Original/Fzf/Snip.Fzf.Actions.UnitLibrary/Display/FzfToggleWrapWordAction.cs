namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-wrap-word</c>: wraps long lines at words, or stops wrapping altogether (measured from <c>--wrap</c>: by word, then off).</summary>
internal sealed class FzfToggleWrapWordAction() : FzfDisplayAction<IFzfDisplaySettings>("toggle-wrap-word")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings)
    {
        settings.IsWrappedByWord = !settings.IsWrappedByWord;
        settings.IsWrapped = settings.IsWrappedByWord;
    }
}
