namespace Snip.Fzf.Actions.Display;

/// <summary><c>toggle-multi-line</c>: gives an item with line feeds one row with <c>␊</c> marks, or a row per line again (measured).</summary>
internal sealed class FzfToggleMultiLineAction() : FzfDisplayAction<IFzfDisplaySettings>("toggle-multi-line")
{
    /// <inheritdoc/>
    protected override void Change(IFzfDisplaySettings settings) => settings.IsMultiLine = !settings.IsMultiLine;
}
