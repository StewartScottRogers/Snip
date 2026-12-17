namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// <c>--squeeze-blank</c> (<c>-s</c>) and <c>--squeeze-limit</c>, translated from bat 0.27.0's printers
/// (<c>src/printer.rs</c>): a run of empty lines prints at most the limit, 1 unless <c>--squeeze-limit</c> says
/// otherwise. A line is empty when it holds nothing but <c>\r</c> and <c>\n</c>; a line of spaces is not.
/// </summary>
/// <remarks>
/// bat's plain printer (no decorations) counts every line it reads, those outside <c>-r</c>'s ranges included,
/// so an out-of-range blank run carries into the range; its decorated printer counts only lines in range. The
/// caller feeds this the lines its printer counts.
/// </remarks>
/// <param name="limit">The most empty lines in a row to print.</param>
public sealed class BlankLineSqueezer(ulong limit)
{
    private ulong emptyRun;

    /// <summary>The most empty lines in a row this squeezer prints.</summary>
    public ulong Limit { get; } = limit;

    /// <summary>
    /// The squeezer bat's options call for: none without <c>-s</c> (<c>--squeeze-limit</c> alone does nothing),
    /// else one with <paramref name="squeezeLimit"/> or 1.
    /// </summary>
    /// <param name="squeezeBlank">Whether <c>-s</c> was given.</param>
    /// <param name="squeezeLimit">The <c>--squeeze-limit</c> value, if given.</param>
    /// <returns>The squeezer, or <see langword="null"/> when blank lines are not squeezed.</returns>
    public static BlankLineSqueezer? ForOptions(bool squeezeBlank, ulong? squeezeLimit) =>
        squeezeBlank ? new BlankLineSqueezer(squeezeLimit ?? 1) : null;

    /// <summary>
    /// Counts the next line and says whether it prints.
    /// </summary>
    /// <param name="line">The line's bytes, with its terminator.</param>
    /// <returns><see langword="false"/> when the line is an empty line past the limit.</returns>
    public bool Admit(ReadOnlySpan<byte> line)
    {
        if (line.ContainsAnyExcept((byte)'\r', (byte)'\n'))
        {
            emptyRun = 0;
            return true;
        }

        emptyRun++;
        return emptyRun <= Limit;
    }
}
