namespace Snip.Fzf.Actions.Commands;

/// <summary>The command <c>become</c> replaces the finder with.</summary>
/// <param name="Command">The command, its placeholders replaced. The files its <c>f</c> flags wrote are kept, as fzf keeps them (measured).</param>
/// <param name="Query">The query, which the finder appends to <c>--history</c> first (measured).</param>
public sealed record FzfBecomeRequest(string Command, string Query);
