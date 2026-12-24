using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Basic;

/// <summary>Runs a verb over DKVP text, as <c>mlr {verb} {flags} file</c> does with DKVP in and out, for tests pinned to mlr 6.24.0's output.</summary>
internal static class VerbRun
{
    /// <summary>Parses the verb's flags from <c>verb flags...</c>, failing the test unless they parse.</summary>
    public static IRecordTransformer Transformer(BasicVerb verb, params string[] flags)
    {
        VerbParse parse = verb.Parse([verb.Name, .. flags], 0);
        Assert.AreEqual(VerbParseOutcome.Parsed, parse.Outcome, parse.ErrorText);
        Assert.AreEqual(flags.Length + 1, parse.End);
        return parse.Transformer!;
    }

    /// <summary>Runs the verb with <paramref name="flags"/> over <paramref name="input"/> and gives the DKVP output.</summary>
    public static string Output(BasicVerb verb, string input, params string[] flags) => Output(Transformer(verb, flags), input);

    /// <summary>Runs a transformer over <paramref name="input"/>, read from a file named <c>in</c>, and gives the DKVP output.</summary>
    public static string Output(IRecordTransformer transformer, string input)
    {
        RecordListSink sink = new();
        long number = 0;
        foreach (MillerMap record in Read(input))
        {
            number++;
            transformer.TransformRecord(record, Context(number), sink);
        }

        transformer.EndOfStream(Context(number), sink);
        return string.Concat(sink.Records.Select(record => Write(record) + "\n"));
    }

    /// <summary>Runs the verb over <paramref name="input"/> and gives what <c>then put -q 'print NR'</c> prints, with commas between.</summary>
    public static string RecordNumbers(BasicVerb verb, string input, params string[] flags)
    {
        IRecordTransformer transformer = Transformer(verb, flags);
        RecordNumberSink sink = new() { Current = Context(0) };
        foreach (MillerMap record in Read(input))
        {
            sink.Current = Context(sink.Current.RecordNumber + 1);
            transformer.TransformRecord(record, sink.Current, sink);
        }

        transformer.EndOfStream(sink.Current, sink);
        return sink.Numbers;
    }

    /// <summary>Parses the verb's flags, which must fail, and gives what Miller writes on standard error.</summary>
    public static VerbParse Failure(BasicVerb verb, params string[] arguments)
    {
        VerbParse parse = verb.Parse([verb.Name, .. arguments], 0);
        Assert.AreEqual(VerbParseOutcome.Failed, parse.Outcome);
        return parse;
    }

    /// <summary>Reads DKVP lines: <c>name=value</c> pairs separated by commas, values inferred.</summary>
    public static List<MillerMap> Read(string input)
    {
        List<MillerMap> records = [];
        foreach (string line in input.ReplaceLineEndings("\n").Split('\n', StringSplitOptions.RemoveEmptyEntries))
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

    /// <summary>Writes a record as one DKVP line.</summary>
    public static string Write(MillerMap record) => string.Join(",", record.Select(field => field.Key + "=" + field.Value.OutputText));

    private static RecordContext Context(long number) => new() { RecordNumber = number, FileRecordNumber = number, FileName = "in", FileNumber = 1 };
}
