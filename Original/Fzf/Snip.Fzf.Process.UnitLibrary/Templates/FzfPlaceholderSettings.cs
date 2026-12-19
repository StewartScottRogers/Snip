using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Process.Templates;

/// <summary>The options that decide how fzf expands its placeholders.</summary>
/// <param name="Shell">The shell the command runs in; it quotes every inserted value that is not raw.</param>
/// <param name="Delimiter">How field expressions split an item (<c>--delimiter</c>).</param>
/// <param name="StripAnsi">Whether ANSI escape sequences are removed from items first (<c>--ansi</c>).</param>
/// <param name="PrintSeparator">What ends each line of a <c>{+f}</c> file: a line feed, or NUL with <c>--print0</c>.</param>
public sealed record FzfPlaceholderSettings(FzfShell Shell, FzfPlaceholderDelimiter Delimiter, bool StripAnsi, string PrintSeparator);
