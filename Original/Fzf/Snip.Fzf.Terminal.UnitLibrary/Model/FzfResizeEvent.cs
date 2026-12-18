namespace Snip.Fzf.Terminal.Model;

/// <summary>The terminal changed size.</summary>
/// <param name="Size">Its new size.</param>
public sealed record FzfResizeEvent(TerminalSize Size) : FzfTerminalEvent;
