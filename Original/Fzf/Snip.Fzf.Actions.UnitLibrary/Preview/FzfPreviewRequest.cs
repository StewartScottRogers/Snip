using Snip.Fzf.Process.Templates;

namespace Snip.Fzf.Actions.Preview;

/// <summary>A preview command to run.</summary>
/// <param name="Command">
/// The command with its temporary files. When it is not runnable (nothing matches and it reads only the current item)
/// nothing runs and the preview shows no text. The command reads the null device, and its standard error is joined into
/// its standard output, so both are shown; its exit code is not (measured).
/// </param>
/// <param name="ScrollOffset">How many of the text's first lines are scrolled past, from <c>+SCROLL[OFFSETS][/DENOM]</c>; at least the header lines are once the text is shown.</param>
public sealed record FzfPreviewRequest(FzfExpandedCommand Command, int ScrollOffset);
