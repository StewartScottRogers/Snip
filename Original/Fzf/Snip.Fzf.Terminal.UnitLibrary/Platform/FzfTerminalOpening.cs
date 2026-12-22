namespace Snip.Fzf.Terminal.Platform;

/// <summary>
/// What <see cref="FzfTerminalFactory.Open"/> returns: <see cref="FzfTerminalOpened"/>, or
/// <see cref="FzfTerminalUnavailable"/> when the process has no controlling terminal it can use.
/// </summary>
public abstract record FzfTerminalOpening;
