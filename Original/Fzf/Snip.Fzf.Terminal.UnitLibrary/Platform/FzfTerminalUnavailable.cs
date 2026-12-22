namespace Snip.Fzf.Terminal.Platform;

/// <summary>No terminal could be opened or put in raw mode, for instance because the process has no controlling terminal.</summary>
/// <param name="Reason">What the operating system said, for a diagnostic; it is not fzf's message.</param>
public sealed record FzfTerminalUnavailable(string Reason) : FzfTerminalOpening;
