namespace Snip.Fzf.Actions.Display;

/// <summary><c>bell</c>: rings the terminal bell (measured: <c>bell+bell</c> writes two U+0007).</summary>
internal sealed class FzfBellAction() : FzfDisplayAction<IFzfScreen>("bell")
{
    /// <inheritdoc/>
    protected override void Change(IFzfScreen screen) => screen.RingBell();
}
