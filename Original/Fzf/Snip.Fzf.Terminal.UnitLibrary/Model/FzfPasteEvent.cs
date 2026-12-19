namespace Snip.Fzf.Terminal.Model;

/// <summary>Text pasted while bracketed paste was on (between <c>ESC[200~</c> and <c>ESC[201~</c>).</summary>
/// <param name="Text">The pasted text, without the brackets.</param>
public sealed record FzfPasteEvent(string Text) : FzfTerminalEvent;
