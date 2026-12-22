namespace Snip.Fzf.Actions.Display;

/// <summary><c>clear-screen</c>: clears the screen and draws it again.</summary>
internal sealed class FzfClearScreenAction() : FzfDisplayAction<IFzfScreen>("clear-screen")
{
    /// <inheritdoc/>
    protected override void Change(IFzfScreen screen) => screen.ClearAndRedraw();
}
