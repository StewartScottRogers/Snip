using System.Globalization;

namespace Snip.Fzf.Render.Borders;

/// <summary>
/// Where a label sits on its border, fzf 0.76.0's <c>labelOpts</c>: a column (zero centres it, a positive one counts
/// from the left from one, a negative one from the right from minus one) and whether it is on the bottom line.
/// </summary>
/// <param name="Column">Zero to centre the label; <c>N</c> to start it in the <c>N</c>th column; <c>-N</c> to end it in the <c>N</c>th column from the right.</param>
/// <param name="Bottom">Whether the label is on the border's bottom line rather than its top line.</param>
public readonly record struct FzfLabelPosition(int Column, bool Bottom)
{
    private static readonly char[] Separators = [',', ':'];

    /// <summary>A centred label on the top line, fzf's default.</summary>
    public static FzfLabelPosition Center { get; } = default;

    /// <summary>
    /// The position a <c>--border-label-pos</c> value gives, as fzf's <c>parseLabelPosition</c> reads it: tokens split
    /// on commas and colons, case ignored, each <c>center</c> (column zero), <c>bottom</c>, <c>top</c> or a column
    /// number, later tokens winning. A value the option checks accepted; no value gives <see cref="Center"/>.
    /// </summary>
    /// <param name="value">The option's value, or null when it is not given.</param>
    /// <returns>The position.</returns>
    /// <exception cref="FormatException">A token is none of the words and not a number (the option checks refuse it first).</exception>
    public static FzfLabelPosition Parse(string? value) =>
        (value ?? string.Empty)
            .ToLowerInvariant()
            .Split(Separators, StringSplitOptions.RemoveEmptyEntries)
            .Aggregate(Center, (position, token) => position.With(token));

    private FzfLabelPosition With(string token) => token switch
    {
        "center" => this with { Column = 0 },
        "bottom" => this with { Bottom = true },
        "top" => this with { Bottom = false },
        _ => this with { Column = int.Parse(token, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture) },
    };
}
