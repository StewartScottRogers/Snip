using System.Text;
using Snip.Miller.Dsl.Evaluator.Verbs;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// Runs <c>mlr [-n] put|filter ...</c> as the pinned mlr 6.24.0 does over a DKVP file named
/// <c>in.dkvp</c>, writing records as DKVP (maps flattened with <c>.</c>), so a test compares with
/// what the binary printed.
/// </summary>
internal static class DslRun
{
    /// <summary>The DKVP input most tests measured mlr with.</summary>
    public const string Input = "a=1,b=2,c=hello\na=3,b=,c=world\na=5,b=x7,c=abc\n";

    public static (string Output, string Error, int ExitCode) Run(string[] arguments, string? input = Input, DslTestEnvironment? fakes = null)
    {
        fakes ??= new DslTestEnvironment();
        DslVerb verb = DslVerbs.All.Single(candidate => candidate.Name == arguments[0]);
        DslVerbParse parse = verb.Parse(arguments, 0, fakes.Environment);
        fakes.StandardOutput.Append(parse.StandardOutputText);
        fakes.StandardError.Append(parse.StandardErrorText);
        int exitCode = parse.ExitCode;
        if (parse.Outcome == DslVerbParseOutcome.Parsed)
        {
            Assert.AreEqual(arguments.Length, parse.End);
            exitCode = Stream(parse.Transformer!, input, fakes);
        }

        // The host holds these small outputs' records until the stream ends, so what tee > stdout and emit > stdout
        // wrote then comes first, as mlr writes it.
        return (fakes.StandardOutputAheadOfRecords.ToString() + fakes.StandardOutput, fakes.StandardError.ToString(), exitCode);
    }

    public static string Dkvp(MillerMap record)
    {
        List<string> pairs = [];
        Flatten(record, string.Empty, pairs);
        return string.Join(',', pairs);
    }

    private static int Stream(IRecordTransformer transformer, string? input, DslTestEnvironment fakes)
    {
        int parsedOutputLength = fakes.StandardOutput.Length;
        DkvpSink sink = new(fakes.StandardOutput);
        string[] lines = input is null ? [] : input.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        RecordContext context = input is null
            ? new RecordContext { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 0 }
            : new RecordContext { RecordNumber = 0, FileRecordNumber = 0, FileName = "in.dkvp", FileNumber = 1 };
        try
        {
            foreach (string line in lines)
            {
                context = context with { RecordNumber = context.RecordNumber + 1, FileRecordNumber = context.FileRecordNumber + 1 };
                transformer.TransformRecord(Parse(line), context, sink);
            }

            transformer.EndOfStream(context, sink);
            return 0;
        }
        catch (MillerDslException exception)
        {
            // mlr writes records and print text in batches of 500 records; where it exits at once (not
            // for a statement's returned error) the batch in flight is lost, here all of the stream.
            if (!exception.WritesEarlierOutput)
            {
                fakes.StandardOutput.Length = parsedOutputLength;
            }

            fakes.StandardError.Append(exception.StandardErrorText);
            return exception.ExitCode;
        }
    }

    private static MillerMap Parse(string line)
    {
        MillerMap record = new();
        foreach (string pair in line.Split(','))
        {
            string[] parts = pair.Split('=', 2);
            record.Put(parts[0], MillerValue.InferFromText(parts[1]));
        }

        return record;
    }

    private static void Flatten(MillerMap map, string prefix, List<string> pairs)
    {
        foreach (KeyValuePair<string, MillerValue> field in map)
        {
            FlattenValue(prefix + field.Key, field.Value, pairs);
        }
    }

    private static void FlattenValue(string name, MillerValue value, List<string> pairs)
    {
        if (value.Kind == MillerValueKind.Map && value.MapValue.Count > 0)
        {
            Flatten(value.MapValue, name + ".", pairs);
        }
        else if (value.Kind == MillerValueKind.Array && value.ArrayValue.Count > 0)
        {
            for (int position = 0; position < value.ArrayValue.Count; position++)
            {
                FlattenValue(name + "." + (position + 1), value.ArrayValue[position], pairs);
            }
        }
        else
        {
            string text = value.Kind switch
            {
                MillerValueKind.Map => "{}",
                MillerValueKind.Array => "[]",
                _ => value.OutputText,
            };
            pairs.Add(name + "=" + text);
        }
    }

    private sealed class DkvpSink(StringBuilder output) : IRecordSink
    {
        public void Emit(MillerMap record) => output.Append(Dkvp(record)).Append('\n');
    }
}
