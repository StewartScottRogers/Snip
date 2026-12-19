namespace Snip.Csvkit.Sql.Functions.Scalar.Printf;

/// <summary>
/// The conversions <c>printf()</c> knows (<c>printf.html</c>) and the code that formats each: integers
/// (<c>d i u x X o p r</c>, <see cref="SqlPrintfIntegers"/>), REALs (<c>f e E g G</c>, <see cref="SqlPrintfReals"/>),
/// text (<c>s z q Q w c</c>, <see cref="SqlPrintfTexts"/>), <c>%%</c> and <c>%n</c>, which takes no argument and writes
/// nothing. Observed, sqlite3 3.50.4: any other character, such as <c>h</c>, <c>F</c> or <c>T</c>, is unknown.
/// </summary>
internal static class SqlPrintfConversions
{
    private const string IntegerConversions = "diuxXopr";

    private static readonly Dictionary<char, Func<SqlPrintfSpecification, SqlPrintfArguments, string>> Converters = new()
    {
        ['d'] = SqlPrintfIntegers.Signed,
        ['i'] = SqlPrintfIntegers.Signed,
        ['r'] = SqlPrintfIntegers.Ordinal,
        ['u'] = SqlPrintfIntegers.Unsigned,
        ['x'] = SqlPrintfIntegers.Unsigned,
        ['X'] = SqlPrintfIntegers.Unsigned,
        ['o'] = SqlPrintfIntegers.Unsigned,
        ['p'] = SqlPrintfIntegers.Unsigned,
        ['f'] = SqlPrintfReals.Format,
        ['e'] = SqlPrintfReals.Format,
        ['E'] = SqlPrintfReals.Format,
        ['g'] = SqlPrintfReals.Format,
        ['G'] = SqlPrintfReals.Format,
        ['s'] = SqlPrintfTexts.Text,
        ['z'] = SqlPrintfTexts.Text,
        ['q'] = SqlPrintfTexts.Quoted,
        ['Q'] = SqlPrintfTexts.Quoted,
        ['w'] = SqlPrintfTexts.Quoted,
        ['c'] = SqlPrintfTexts.Character,
        ['%'] = (specification, _) => SqlPrintfPadding.Pad("%", 1, specification),
        ['n'] = (_, _) => string.Empty,
    };

    /// <summary>True for a conversion character <c>printf()</c> knows.</summary>
    internal static bool IsKnown(char conversion) => Converters.ContainsKey(conversion);

    /// <summary>
    /// The text of one conversion, or <see langword="null"/> when its width, or an integer's precision, passes a billion
    /// bytes (observed: <c>printf('%2000000000d', 1)</c> is NULL).
    /// </summary>
    internal static string? Convert(SqlPrintfSpecification specification, SqlPrintfArguments arguments)
    {
        bool growsPastLimit = specification.Width > SqlScalarArguments.LengthLimit
            || (IntegerConversions.Contains(specification.Conversion, StringComparison.Ordinal) && specification.Precision > SqlScalarArguments.LengthLimit);
        return growsPastLimit ? null : Converters[specification.Conversion](specification, arguments);
    }
}
