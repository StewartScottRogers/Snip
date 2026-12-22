using Snip.Fzf.Options.Typed.Sizes;
using Snip.Fzf.Query;

namespace Snip.Fzf.Actions.Mouse;

/// <summary>The header's text as <see cref="FzfClickedWords"/> reads it.</summary>
/// <param name="TextLines">The lines of <c>--header</c>; colour codes are allowed.</param>
/// <param name="InputLines">The <c>--header-lines</c> records, in input order.</param>
/// <param name="Layout">The layout, which orders the two.</param>
/// <param name="Delimiter">How a line is split into words (<c>--delimiter</c>).</param>
/// <param name="Tabstop">The columns of a tab stop (<c>--tabstop</c>).</param>
public sealed record FzfHeaderText(IReadOnlyList<string> TextLines, IReadOnlyList<string> InputLines, FzfLayout Layout, FzfFieldDelimiter Delimiter, int Tabstop)
{
    /// <summary>Gets every line in the order <c>FZF_CLICK_HEADER_LINE</c> counts them: from the top of the screen.</summary>
    public IReadOnlyList<string> LinesFromTop => Layout switch
    {
        FzfLayout.Reverse => TextLines.Concat(InputLines).ToList(),
        FzfLayout.ReverseList => InputLines.Concat(TextLines).ToList(),
        _ => InputLines.Reverse().Concat(TextLines).ToList(),
    };
}
