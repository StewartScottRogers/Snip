namespace Snip.Miller.Formats.Pprint;

/// <summary>The characters of barred PPRINT's border: its top, middle and bottom rules and the bars between cells.</summary>
internal sealed record PprintBorder
{
    /// <summary>Gets the rule above the header: its start, the joint between columns, and its end.</summary>
    public required (string Start, string Joint, string End) Top { get; init; }

    /// <summary>Gets the rule between the header and the data.</summary>
    public required (string Start, string Joint, string End) Middle { get; init; }

    /// <summary>Gets the rule below the last row.</summary>
    public required (string Start, string Joint, string End) Bottom { get; init; }

    /// <summary>Gets the character a rule repeats over each column's width.</summary>
    public required string Line { get; init; }

    /// <summary>Gets what starts a row.</summary>
    public required string RowStart { get; init; }

    /// <summary>Gets what goes between two cells of a row.</summary>
    public required string RowJoint { get; init; }

    /// <summary>Gets what ends a row.</summary>
    public required string RowEnd { get; init; }

    /// <summary>Makes the border: ASCII <c>+</c>, <c>-</c> and <c>|</c>, or Unicode box-drawing characters; the field separator pads each bar.</summary>
    /// <param name="fieldSeparator">The output field separator.</param>
    /// <param name="unicode">Whether to draw with box-drawing characters.</param>
    /// <returns>The border.</returns>
    public static PprintBorder Create(string fieldSeparator, bool unicode)
    {
        string bar = unicode ? "│" : "|";
        return new PprintBorder
        {
            Top = unicode ? ("┌─", "─┬─", "─┐") : ("+-", "-+-", "-+"),
            Middle = unicode ? ("├─", "─┼─", "─┤") : ("+-", "-+-", "-+"),
            Bottom = unicode ? ("└─", "─┴─", "─┘") : ("+-", "-+-", "-+"),
            Line = unicode ? "─" : "-",
            RowStart = bar + fieldSeparator,
            RowJoint = fieldSeparator + bar + fieldSeparator,
            RowEnd = fieldSeparator + bar,
        };
    }
}
