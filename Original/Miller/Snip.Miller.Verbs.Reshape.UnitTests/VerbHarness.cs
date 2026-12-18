using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Runs one verb of the catalogue over DKVP records, as <c>mlr {verb} {flags} in.dkvp</c> does.</summary>
internal static class VerbHarness
{
    /// <summary>Parses the command line, constructs the verb and streams the records through it.</summary>
    /// <param name="commandLine">The verb and its flags, separated by single spaces (two spaces make an empty argument).</param>
    /// <param name="input">The DKVP records.</param>
    /// <param name="header">The header every record's context carries, or <see langword="null"/>.</param>
    /// <returns>The emitted records.</returns>
    public static IReadOnlyList<MillerMap> Run(string commandLine, string input, IReadOnlyList<string>? header = null)
    {
        string[] arguments = commandLine.Split(' ');
        VerbParseResult parsed = ReshapeVerbCatalogue.Find(arguments[0])!.Parse(arguments, 0);
        Assert.AreEqual(VerbParseOutcome.Parsed, parsed.Outcome, parsed.StandardError);
        return Stream(parsed.Construct(), DkvpText.Read(input), header);
    }

    /// <summary>Streams records through a transformer and then the end of the stream.</summary>
    /// <param name="transformer">The transformer.</param>
    /// <param name="records">The records.</param>
    /// <param name="header">The header every record's context carries, or <see langword="null"/>.</param>
    /// <returns>The emitted records.</returns>
    public static IReadOnlyList<MillerMap> Stream(IRecordTransformer transformer, IEnumerable<MillerMap> records, IReadOnlyList<string>? header = null)
    {
        RecordListSink sink = new();
        long recordNumber = 0;
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "in.dkvp", FileNumber = 1, HeaderFieldNames = header };
        foreach (MillerMap record in records)
        {
            recordNumber++;
            context = context with { RecordNumber = recordNumber, FileRecordNumber = recordNumber };
            transformer.TransformRecord(record, context, sink);
        }

        transformer.EndOfStream(context, sink);
        return sink.Records;
    }

    /// <summary>Parses a command line that must fail and gives what mlr writes to stderr.</summary>
    /// <param name="commandLine">The verb and its flags, separated by single spaces.</param>
    /// <returns>The parse result.</returns>
    public static VerbParseResult Parse(string commandLine)
    {
        string[] arguments = commandLine.Split(' ');
        return ReshapeVerbCatalogue.Find(arguments[0])!.Parse(arguments, 0);
    }

    /// <summary>Gives what mlr writes to stderr for a parse: its failure, or the failure constructing the verb.</summary>
    /// <param name="result">The parse result.</param>
    /// <returns>The stderr text.</returns>
    public static string StandardError(VerbParseResult result)
    {
        if (result.Outcome != VerbParseOutcome.Parsed)
        {
            return result.StandardError;
        }

        try
        {
            result.Construct();
            return string.Empty;
        }
        catch (VerbConstructionException exception)
        {
            return exception.Message + "\n";
        }
    }
}
