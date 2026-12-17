namespace Snip.Csvkit.Agate.Csv;

/// <summary>
/// agate 1.14.2's <c>agate.csv.Sniffer</c> (<c>agate/csv_py3.py</c>): CPython's sniffer over agate's
/// possible delimiters, turning a failure into a <c>RuntimeWarning</c> and no dialect.
/// </summary>
public static class AgateSniffer
{
    /// <summary>agate's <c>POSSIBLE_DELIMITERS</c>.</summary>
    public static readonly IReadOnlyList<char> PossibleDelimiters = [',', '\t', ';', ' ', ':', '|'];

    /// <summary>Sniffs <paramref name="sample"/>'s dialect.</summary>
    /// <param name="sample">The start of the CSV text.</param>
    /// <returns>The dialect, or no dialect and the warning text agate gives.</returns>
    public static AgateSniffResult Sniff(string sample)
    {
        try
        {
            return new AgateSniffResult(CsvSniffer.Sniff(sample, PossibleDelimiters), null);
        }
        catch (CsvException error)
        {
            return new AgateSniffResult(null, "Error sniffing CSV dialect: " + error.Message);
        }
    }
}
