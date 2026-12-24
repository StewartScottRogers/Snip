using System.Text;
using Snip.Miller.Dsl.Functions;
using Snip.Miller.Dsl.Functions.StringFunctions;
using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// Runs one catalogue entry over DKVP records as <c>mlr {verb} {flags}</c> does, with the real DSL functions and with
/// files and standard error in memory. Every verb family's test project links this file.
/// </summary>
/// <param name="entry">The verb.</param>
internal sealed class VerbTestRun(VerbEntry entry)
{
    /// <summary>Gets the files a flag can name, by path; any other is missing.</summary>
    public Dictionary<string, string> Files { get; } = new(StringComparer.Ordinal);

    /// <summary>Gets what the verb warned on standard error.</summary>
    public StringWriter StandardError { get; } = new();

    /// <summary>Gets the source of random numbers, which the DSL functions share.</summary>
    public IMillerRandomSource RandomSource { get; init; } = new MillerRandomSource(1);

    /// <summary>Gets a value indicating whether text is inferred as with <c>-O</c>.</summary>
    public bool LeadingZeroIsOctal { get; init; }

    /// <summary>Gets the run's cancellation, which the sink gives the verb and does not look at itself.</summary>
    public CancellationToken Cancellation { get; init; }

    /// <summary>Gets <c>--flatsep</c>.</summary>
    public string FlattenSeparator { get; init; } = ".";

    /// <summary>Gets the contexts the emitted records carried, in order.</summary>
    public List<RecordContext> Contexts { get; } = [];

    /// <summary>Gets the context the verb gave the end of the stream, or <see langword="null"/> when it left it alone.</summary>
    public RecordContext? EndContext { get; private set; }

    /// <summary>Reads the verb's flags.</summary>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The result.</returns>
    public VerbParseResult Parse(params string[] flags) => entry.Parse([entry.Name, .. flags], 0, this.Open);

    /// <summary>Reads the flags, constructs the verb and streams records through it.</summary>
    /// <param name="dkvp">The records, one line each, <c>a=1,b=2</c>.</param>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The emitted records as DKVP lines.</returns>
    public string Run(string dkvp, params string[] flags)
    {
        VerbParseResult parse = this.Parse(flags);
        Assert.AreEqual(VerbParseOutcome.Parsed, parse.Outcome, parse.StandardError);
        IRecordTransformer transformer = parse.Construct(this.Surroundings());
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 1 };
        StringWriter output = new();
        foreach (string line in dkvp.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            context = context with { RecordNumber = context.RecordNumber + 1, FileRecordNumber = context.FileRecordNumber + 1 };
            transformer.TransformRecord(this.Read(line), context, new DkvpSink(this, output, context));
        }

        transformer.EndOfStream(context, new DkvpSink(this, output, context));
        return output.ToString();
    }

    /// <summary>Reads the flags, constructs the verb and streams records through it that DKVP text cannot hold.</summary>
    /// <param name="records">The records.</param>
    /// <param name="flags">The arguments after the verb's name.</param>
    /// <returns>The emitted records.</returns>
    public IReadOnlyList<MillerMap> RunOn(IEnumerable<MillerMap> records, params string[] flags)
    {
        VerbParseResult parse = this.Parse(flags);
        Assert.AreEqual(VerbParseOutcome.Parsed, parse.Outcome, parse.StandardError);
        IRecordTransformer transformer = parse.Construct(this.Surroundings());
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 1 };
        RecordListSink sink = new();
        foreach (MillerMap record in records)
        {
            context = context with { RecordNumber = context.RecordNumber + 1, FileRecordNumber = context.FileRecordNumber + 1 };
            transformer.TransformRecord(record, context, sink);
        }

        transformer.EndOfStream(context, sink);
        return sink.Records;
    }

    /// <summary>Makes records whose field <c>a</c> holds arrays nested so many levels deep and whose field <c>x</c> counts them from 1.</summary>
    /// <param name="levels">The levels of each record.</param>
    /// <returns>The records.</returns>
    public static IEnumerable<MillerMap> DeepRecords(params int[] levels)
    {
        foreach ((int index, int depth) in levels.Index())
        {
            MillerValue nested = MillerValue.FromArray([]);
            for (int level = 1; level < depth; level++)
            {
                nested = MillerValue.FromArray([nested]);
            }

            MillerMap record = new();
            record.Put("a", nested);
            record.Put("x", MillerValue.FromInt(index + 1));
            yield return record;
        }
    }

    /// <summary>Makes the surroundings the verb is constructed with.</summary>
    /// <returns>The surroundings.</returns>
    public VerbSurroundings Surroundings()
    {
        MillerFunctionRegistry functions = MillerFunctionRegistrars.CreateRegistry();
        NoSystem system = new();
        MillerFunctionContext context = new(TimeProvider.System, system, system, system) { RandomSource = this.RandomSource };
        return new VerbSurroundings
        {
            FindFunction = (name, argumentCount) =>
            {
                MillerFunctionResolution resolution = functions.Resolve(name, argumentCount);
                MillerFunction function = resolution.Implementation ?? throw new ArgumentException(resolution.Message, nameof(name));
                return arguments => Call(function, new MillerFunctionCall(name, arguments, context));
            },
            RandomDraws = new SharedDraws(this.RandomSource),
            StandardError = this.StandardError,
            FlattenSeparator = this.FlattenSeparator,
            InferType = this.Infer,
        };
    }

    /// <summary>Calls the function; a regex that does not parse stops the verb, as it stops mlr.</summary>
    private static MillerValue Call(MillerFunction function, MillerFunctionCall call)
    {
        try
        {
            return function(call);
        }
        catch (MillerRegexException exception)
        {
            throw new VerbStoppedException(exception.Message + "\n", exception);
        }
    }

    private MemoryStream Open(string path) => this.Files.TryGetValue(path, out string? text)
        ? new MemoryStream(Encoding.UTF8.GetBytes(text))
        : throw new IOException($"open {path}: no such file or directory");

    private MillerValue Infer(string text) => MillerValue.InferFromText(text, this.LeadingZeroIsOctal);

    private MillerMap Read(string line)
    {
        MillerMap record = new();
        foreach (string field in line.Split(','))
        {
            string[] pair = field.Split('=', 2);
            record.Put(pair[0], this.Infer(pair[1]));
        }

        return record;
    }

    private sealed class DkvpSink(VerbTestRun run, StringWriter output, RecordContext current) : IRecordSink
    {
        public CancellationToken Cancellation => run.Cancellation;

        public void Emit(MillerMap record) => this.Emit(record, current);

        public void Emit(MillerMap record, RecordContext context)
        {
            run.Contexts.Add(context);
            output.Write(string.Join(',', record.Select(field => $"{field.Key}={field.Value.OutputText}")) + "\n");
        }

        public void EndStreamAs(RecordContext context) => run.EndContext = context;
    }

    private sealed class SharedDraws(IMillerRandomSource source) : IVerbRandomDraws
    {
        public double NextFloat64() => source.NextFloat64();

        public uint NextUInt32() => source.NextUInt32();

        public long NextInt63() => source.NextInt63();
    }

    /// <summary>A system with no commands, no files to ask about and UTC as its only time zone.</summary>
    private sealed class NoSystem : IMillerTimeZoneLookup, IMillerSystemRunner, IMillerFileStatusReader
    {
        public string? HostName => null;

        public string OperatingSystemName => "linux";

        public TimeZoneInfo? FindTimeZone(string name) => name == "UTC" ? TimeZoneInfo.Utc : null;

        public string? RunShellCommand(string commandLine) => null;

        public string? RunProgram(MillerProgramRequest request) => null;

        public MillerFileStatus? ReadStatus(string path) => null;
    }
}
