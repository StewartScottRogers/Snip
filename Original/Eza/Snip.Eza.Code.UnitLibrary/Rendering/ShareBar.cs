namespace Snip.Eza.Code.Rendering;

/// <summary>
/// The bar after a language's share, measured on eza 0.23.5: 16 columns for the language with the most code and the
/// others in proportion, to the nearest eighth of a column (a tie goes up), but at least an eighth for any code at all.
/// </summary>
internal static class ShareBar
{
    private const int EighthsPerColumn = 8;
    private const int FullEighths = 16 * EighthsPerColumn;

    private static readonly string[] PartialBlocks = ["", "▏", "▎", "▍", "▌", "▋", "▊", "▉"];

    /// <summary>Draws a bar.</summary>
    /// <param name="code">The language's code lines.</param>
    /// <param name="mostCode">The code lines of the language with the most.</param>
    /// <returns>The bar; empty for no code.</returns>
    public static string Draw(long code, long mostCode)
    {
        if (code == 0)
        {
            return string.Empty;
        }

        int eighths = Math.Max(1, (int)Math.Round((double)code / mostCode * FullEighths, MidpointRounding.AwayFromZero));
        return new string('█', eighths / EighthsPerColumn) + PartialBlocks[eighths % EighthsPerColumn];
    }
}
