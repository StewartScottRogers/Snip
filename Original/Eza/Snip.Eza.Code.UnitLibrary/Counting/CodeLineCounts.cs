namespace Snip.Eza.Code.Counting;

/// <summary>How many lines of each kind a file, or several, holds.</summary>
/// <param name="Code">The lines holding anything but comments and white space.</param>
/// <param name="Comments">The lines holding only comments, white space inside a block comment included.</param>
/// <param name="Blanks">The lines of white space outside a block comment.</param>
internal readonly record struct CodeLineCounts(long Code, long Comments, long Blanks)
{
    /// <summary>Gets the number of lines.</summary>
    public long Lines => Code + Comments + Blanks;

    /// <summary>Adds two counts, kind by kind.</summary>
    /// <param name="left">One count.</param>
    /// <param name="right">The other.</param>
    /// <returns>The sum.</returns>
    public static CodeLineCounts operator +(CodeLineCounts left, CodeLineCounts right) =>
        new(left.Code + right.Code, left.Comments + right.Comments, left.Blanks + right.Blanks);
}
