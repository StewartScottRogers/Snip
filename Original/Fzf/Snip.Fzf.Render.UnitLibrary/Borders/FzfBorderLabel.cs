using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Render.Borders;

/// <summary>A label printed on a border (<c>--border-label</c> and the sections' own label options).</summary>
/// <param name="Text">The label, with any colour codes and tabs; only its first line is drawn, and an empty one draws nothing.</param>
/// <param name="Position">Where it sits on the border.</param>
/// <param name="Style">The style it is drawn in (<c>FzfStyles.BorderLabel</c> and the like).</param>
/// <param name="Ellipsis">What ends a label without colours or tabs cut to the border's width (<c>--ellipsis</c>; fzf's default is <see cref="DefaultEllipsis"/>, <c>..</c> under <c>--no-unicode</c>).</param>
public sealed record FzfBorderLabel(string Text, FzfLabelPosition Position, CellStyle Style, string Ellipsis)
{
    /// <summary>fzf 0.76.0's ellipsis when <c>--ellipsis</c> is not given and Unicode is on.</summary>
    public const string DefaultEllipsis = "··";

    private const int DefaultTabstop = 8;

    /// <summary>The columns between tab stops (<c>--tabstop</c>).</summary>
    public int Tabstop { get; init; } = DefaultTabstop;

    /// <summary>Whether the label's own colours are shown; under <c>--no-color</c> or <c>NO_COLOR</c> only their attributes are.</summary>
    public bool Colored { get; init; } = true;
}
