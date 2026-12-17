using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// CPython 3.14's <c>csv.Sniffer.sniff</c> (<c>Lib/csv.py</c>): guesses the delimiter and quote character
/// first from quoted text (<c>_guess_quote_and_delimiter</c>), then from how evenly each character
/// recurs across lines (<c>_guess_delimiter</c>). Python's <c>\w</c> is a letter, a number or an underscore.
/// </summary>
public static class CsvSniffer
{
    private const string Word = @"\p{L}\p{N}_";
    private const RegexOptions QuoteOptions = RegexOptions.Singleline | RegexOptions.Multiline | RegexOptions.CultureInvariant;

    private static readonly Regex[] QuotePatterns =
    [
        new($@"(?<delim>[^{Word}\n""'])(?<space> ?)(?<quote>[""']).*?\k<quote>\k<delim>", QuoteOptions),
        new($@"(?:^|\n)(?<quote>[""']).*?\k<quote>(?<delim>[^{Word}\n""'])(?<space> ?)", QuoteOptions),
        new($@"(?<delim>[^{Word}\n""'])(?<space> ?)(?<quote>[""']).*?\k<quote>(?:$|\n)", QuoteOptions),
        new($@"(?:^|\n)(?<quote>[""']).*?\k<quote>(?:$|\n)", QuoteOptions),
    ];

    private static readonly char[] Preferred = [',', '\t', ';', ' ', ':'];

    /// <summary>Guesses <paramref name="sample"/>'s dialect, as <c>csv.Sniffer().sniff(sample, delimiters)</c> does.</summary>
    /// <param name="sample">The start of the CSV text.</param>
    /// <param name="delimiters">The characters the delimiter may be, or <see langword="null"/> for any.</param>
    /// <returns>
    /// The sniffed dialect's attributes: the delimiter, quote character (<c>"</c> when none was seen),
    /// doublequote and skipinitialspace guessed, line terminator <c>\r\n</c> and quoting minimal.
    /// </returns>
    /// <exception cref="CsvException"><c>Could not determine delimiter</c>.</exception>
    public static CsvDialectOptions Sniff(string sample, IReadOnlyList<char>? delimiters = null)
    {
        ArgumentNullException.ThrowIfNull(sample);
        (string quoteChar, bool doubleQuote, string delimiter, bool skipInitialSpace) = GuessQuoteAndDelimiter(sample, delimiters);
        if (delimiter.Length == 0)
        {
            (delimiter, skipInitialSpace) = CsvDelimiterGuesser.Guess(sample, delimiters, Preferred);
        }

        if (delimiter.Length == 0)
        {
            throw new CsvException("Could not determine delimiter");
        }

        return new CsvDialectOptions
        {
            Delimiter = delimiter,
            QuoteChar = quoteChar.Length == 0 ? "\"" : quoteChar,
            DoubleQuote = doubleQuote,
            SkipInitialSpace = skipInitialSpace,
            LineTerminator = "\r\n",
            Quoting = CsvQuoting.Minimal,
        };
    }

    private static (string QuoteChar, bool DoubleQuote, string Delimiter, bool SkipInitialSpace) GuessQuoteAndDelimiter(
        string data, IReadOnlyList<char>? delimiters)
    {
        MatchCollection? matches = QuotePatterns.Select(pattern => pattern.Matches(data)).FirstOrDefault(found => found.Count > 0);
        if (matches is null)
        {
            return (string.Empty, false, string.Empty, false);
        }

        return CountQuotesAndDelimiters(data, matches, delimiters);
    }

    private static (string QuoteChar, bool DoubleQuote, string Delimiter, bool SkipInitialSpace) CountQuotesAndDelimiters(
        string data, MatchCollection matches, IReadOnlyList<char>? delimiters)
    {
        OrderedCounter quotes = new();
        OrderedCounter delims = new();
        int spaces = 0;
        foreach (Match match in matches)
        {
            quotes.Increment(match.Groups["quote"].Value);
            CountDelimiter(match.Groups["delim"], delims, delimiters);
            spaces += match.Groups["space"].Length > 0 ? 1 : 0;
        }

        string quoteChar = quotes.MaxKey();
        string delimiter = delims.Any ? delims.MaxKey() : string.Empty;
        bool skipInitialSpace = delims.Any && delims.CountOf(delimiter) == spaces;
        return (quoteChar, HasDoubledQuotes(data, delimiter, quoteChar), delimiter, skipInitialSpace);
    }

    private static void CountDelimiter(Group delim, OrderedCounter delims, IReadOnlyList<char>? delimiters)
    {
        if (delim.Success && IsCandidate(delim.Value, delimiters))
        {
            delims.Increment(delim.Value);
        }
    }

    private static bool IsCandidate(string delimiter, IReadOnlyList<char>? delimiters) =>
        delimiters is null || delimiters.Contains(delimiter[0]);

    private static bool HasDoubledQuotes(string data, string delimiter, string quoteChar)
    {
        string delim = delimiter.Length == 0 ? string.Empty : string.Create(CultureInfo.InvariantCulture, $@"\u{(int)delimiter[0]:x4}");
        string pattern = $@"(({delim})|^)[^{Word}]*{quoteChar}[^{delim}\n]*{quoteChar}[^{delim}\n]*{quoteChar}[^{Word}]*(({delim})|$)";
        return Regex.IsMatch(data, pattern, RegexOptions.Multiline | RegexOptions.CultureInvariant);
    }
}
