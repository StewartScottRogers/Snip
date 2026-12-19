using System.Text.RegularExpressions;

namespace Snip.Csvkit.In2csv.Excel;

/// <summary>
/// openpyxl 3.1.5's <c>openpyxl/styles/numbers.py</c>: the built-in number formats Excel numbers 0 to 49, and
/// <c>is_date_format</c> and <c>is_timedelta_format</c>, which decide whether a cell's serial number is read as a
/// date or a duration.
/// </summary>
internal static class OpenpyxlNumberFormats
{
    /// <summary><c>BUILTIN_FORMATS_MAX_SIZE</c>: custom format identifiers start here once normalised.</summary>
    public const int BuiltinFormatsMaxSize = 164;

    /// <summary><c>BUILTIN_FORMATS</c>.</summary>
    public static readonly IReadOnlyDictionary<int, string> BuiltinFormats = new Dictionary<int, string>
    {
        [0] = "General",
        [1] = "0",
        [2] = "0.00",
        [3] = "#,##0",
        [4] = "#,##0.00",
        [5] = "\"$\"#,##0_);(\"$\"#,##0)",
        [6] = "\"$\"#,##0_);[Red](\"$\"#,##0)",
        [7] = "\"$\"#,##0.00_);(\"$\"#,##0.00)",
        [8] = "\"$\"#,##0.00_);[Red](\"$\"#,##0.00)",
        [9] = "0%",
        [10] = "0.00%",
        [11] = "0.00E+00",
        [12] = "# ?/?",
        [13] = "# ??/??",
        [14] = "mm-dd-yy",
        [15] = "d-mmm-yy",
        [16] = "d-mmm",
        [17] = "mmm-yy",
        [18] = "h:mm AM/PM",
        [19] = "h:mm:ss AM/PM",
        [20] = "h:mm",
        [21] = "h:mm:ss",
        [22] = "m/d/yy h:mm",
        [37] = "#,##0_);(#,##0)",
        [38] = "#,##0_);[Red](#,##0)",
        [39] = "#,##0.00_);(#,##0.00)",
        [40] = "#,##0.00_);[Red](#,##0.00)",
        [41] = @"_(* #,##0_);_(* \(#,##0\);_(* ""-""_);_(@_)",
        [42] = @"_(""$""* #,##0_);_(""$""* \(#,##0\);_(""$""* ""-""_);_(@_)",
        [43] = @"_(* #,##0.00_);_(* \(#,##0.00\);_(* ""-""??_);_(@_)",
        [44] = @"_(""$""* #,##0.00_)_(""$""* \(#,##0.00\)_(""$""* ""-""??_)_(@_)",
        [45] = "mm:ss",
        [46] = "[h]:mm:ss",
        [47] = "mmss.0",
        [48] = "##0.0E+0",
        [49] = "@",
    };

    /// <summary><c>BUILTIN_FORMATS_REVERSE</c>: a built-in format's identifier by its code.</summary>
    public static readonly IReadOnlyDictionary<string, int> BuiltinFormatsReverse =
        BuiltinFormats.ToDictionary(pair => pair.Value, pair => pair.Key, StringComparer.Ordinal);

    /// <summary>
    /// <c>is_date_format(fmt)</c>: the first section, without quoted literals and bracketed locales or colours, holds
    /// a <c>d</c>, <c>m</c>, <c>h</c>, <c>y</c> or <c>s</c> in either case not after <c>_</c> or <c>\</c>.
    /// </summary>
    /// <param name="format">The format code, or <see langword="null"/>.</param>
    /// <returns>Whether it formats a date or time.</returns>
    public static bool IsDateFormat(string? format) =>
        format is not null && DatePart.IsMatch(StripPattern.Replace(FirstSection(format), string.Empty));

    /// <summary><c>is_timedelta_format(fmt)</c>: the first section holds an elapsed <c>[h]</c>, <c>[m]</c> or <c>[s]</c> part.</summary>
    /// <param name="format">The format code, or <see langword="null"/>.</param>
    /// <returns>Whether it formats a duration.</returns>
    public static bool IsTimeDeltaFormat(string? format) =>
        format is not null && TimeDeltaPattern.IsMatch(FirstSection(format));

    private static string FirstSection(string format) => format.Split(';')[0];

    private static readonly Regex StripPattern = new(@""".*?""|\[(?!hh?\]|mm?\]|ss?\])[^\]]*\]", RegexOptions.CultureInvariant);

    private static readonly Regex DatePart = new(@"(?<![_\\])[dmhysDMHYS]", RegexOptions.CultureInvariant);

    private static readonly Regex TimeDeltaPattern = new(@"\[hh?\](:mm(:ss(\.0*)?)?)?|\[mm?\](:ss(\.0*)?)?|\[ss?\](\.0*)?", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);
}
