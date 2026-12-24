using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Stats;

/// <summary>
/// Runs a stats verb as <c>mlr {verb} {flags} fixture</c> would, over DKVP text, and writes what
/// came out in the form the tests pin from mlr 6.24.0: the output records as DKVP, then
/// <c>--- stderr</c>, standard error, and <c>--- exit {code}</c>. mlr loses the records it had
/// not yet written when it stops on an error, so a run that fails gives no records.
/// </summary>
internal static class StatsVerbRunner
{
    /// <summary>Runs a verb.</summary>
    /// <param name="arguments">The verb and its flags, separated by single spaces.</param>
    /// <param name="fixture">The DKVP input, one record per line, or empty for none.</param>
    /// <returns>The pinned form of the run.</returns>
    public static string Run(string arguments, string fixture)
    {
        List<string> argv = ["mlr", .. arguments.Split(' ', StringSplitOptions.RemoveEmptyEntries)];
        StatsVerbRegistration registration = StatsVerbCatalogue.Registrations.Single(entry => entry.Name == argv[1]);
        VerbParseOutcome outcome = registration.ParseFlags(argv, 1);
        if (outcome.IsHelpRequest)
        {
            return registration.UsageText + "--- stderr\n--- exit 0\n";
        }

        if (outcome.ErrorMessage is not null)
        {
            return $"--- stderr\n{outcome.ErrorMessage}\n--- exit {outcome.ExitCode}\n";
        }

        RecordListSink sink = new();
        try
        {
            Feed(outcome.Transformer!, fixture, sink);
        }
        catch (VerbRuntimeException exception)
        {
            return $"--- stderr\n{exception.StandardErrorText}--- exit {exception.ExitCode}\n";
        }

        StringBuilder output = new();
        foreach (MillerMap record in sink.Records)
        {
            output.Append(FormatDkvp(record)).Append('\n');
        }

        return output.Append("--- stderr\n--- exit 0\n").ToString();
    }

    /// <summary>Runs a verb and gives what <c>then put -q 'print NR'</c> prints, with commas between.</summary>
    /// <param name="arguments">The verb and its flags, separated by single spaces.</param>
    /// <param name="fixture">The DKVP input, one record per line.</param>
    /// <returns>The <c>NR</c> the next verb sees with each record.</returns>
    public static string RecordNumbers(string arguments, string fixture)
    {
        List<string> argv = ["mlr", .. arguments.Split(' ')];
        IRecordTransformer transformer = StatsVerbCatalogue.Registrations.Single(entry => entry.Name == argv[1]).ParseFlags(argv, 1).Transformer!;
        RecordNumberSink sink = new() { Current = Context(0) };
        foreach (MillerMap record in ParseDkvp(fixture))
        {
            sink.Current = Context(sink.Current.RecordNumber + 1);
            transformer.TransformRecord(record, sink.Current, sink);
        }

        transformer.EndOfStream(sink.Current, sink);
        return sink.Numbers;
    }

    /// <summary>Reads DKVP text into records, inferring each value's type as mlr does.</summary>
    /// <param name="fixture">One record per line.</param>
    /// <returns>The records.</returns>
    public static List<MillerMap> ParseDkvp(string fixture)
    {
        List<MillerMap> records = [];
        foreach (string line in fixture.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            MillerMap record = new();
            foreach (string pair in line.Split(','))
            {
                int equals = pair.IndexOf('=', StringComparison.Ordinal);
                record.Put(pair[..equals], MillerValue.InferFromText(pair[(equals + 1)..]));
            }

            records.Add(record);
        }

        return records;
    }

    /// <summary>Writes a record as DKVP.</summary>
    /// <param name="record">The record.</param>
    /// <returns>Its DKVP line, without the line feed.</returns>
    public static string FormatDkvp(MillerMap record) =>
        string.Join(',', record.Select(field => field.Key + "=" + field.Value.OutputText));

    /// <summary>Runs records through a transformer and on to end of stream.</summary>
    /// <param name="transformer">The transformer.</param>
    /// <param name="fixture">The DKVP input.</param>
    /// <param name="sink">Where the records go.</param>
    public static void Feed(IRecordTransformer transformer, string fixture, IRecordSink sink)
    {
        long number = 0;
        foreach (MillerMap record in ParseDkvp(fixture))
        {
            number++;
            transformer.TransformRecord(record, Context(number), sink);
        }

        transformer.EndOfStream(Context(number), sink);
    }

    private static RecordContext Context(long number) =>
        new() { RecordNumber = number, FileRecordNumber = number, FileName = "fixture.dkvp", FileNumber = 1 };
}
