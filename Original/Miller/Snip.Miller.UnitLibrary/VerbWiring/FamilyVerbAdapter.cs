using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// A verb of any family library written against <c>Snip.Miller.Verbs.Contracts</c> (ADR-0233). It gives the verb its
/// <see cref="VerbSurroundings"/>, and turns a <see cref="VerbStoppedException"/> into the end of the run: while the
/// verb is constructed, its message; on a record, a <see cref="MillerStopException"/>, which loses the output in flight.
/// </summary>
/// <param name="entry">The verb's entry in its family's catalogue.</param>
internal sealed class FamilyVerbAdapter(VerbEntry entry) : IMillerVerb
{
    /// <inheritdoc/>
    public string Name => entry.Name;

    /// <inheritdoc/>
    public string Usage => entry.Usage;

    /// <inheritdoc/>
    public bool IgnoresInput => entry.IgnoresInput;

    /// <inheritdoc/>
    public bool SkipsTrivialInputLines => entry.SkipsTrivialInputLines;

    /// <inheritdoc/>
    public MillerVerbAnswer Scan(IReadOnlyList<string> arguments, int verbIndex, IMillerFiles files)
    {
        VerbParseResult parse = entry.Parse(arguments, verbIndex, files.OpenVerbFile);
        return parse.Outcome == VerbParseOutcome.Parsed ? MillerVerbAnswer.Ran(parse.NextArgumentIndex, null) : Stopped(parse);
    }

    /// <inheritdoc/>
    public MillerVerbAnswer Build(IReadOnlyList<string> arguments, MillerVerbSeams seams)
    {
        VerbParseResult parse = entry.Parse(arguments, 0, seams.Files.OpenVerbFile);
        if (parse.Outcome != VerbParseOutcome.Parsed)
        {
            return Stopped(parse);
        }

        try
        {
            return MillerVerbAnswer.Ran(parse.NextArgumentIndex, new StoppableTransformer(parse.Construct(FamilyVerbSurroundings.Of(seams))));
        }
        catch (VerbStoppedException exception)
        {
            return MillerVerbAnswer.Stopped(exception.StandardOutputText, exception.StandardErrorText, exception.ExitCode);
        }
    }

    private static MillerVerbAnswer Stopped(VerbParseResult parse) => MillerVerbAnswer.Stopped(parse.StandardOutput, parse.StandardError, parse.ExitCode);

    private sealed class StoppableTransformer(IRecordTransformer transformer) : IRecordTransformer
    {
        public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
        {
            try
            {
                transformer.TransformRecord(record, context, sink);
            }
            catch (VerbStoppedException exception)
            {
                throw new MillerStopException(exception.StandardErrorText, exception) { ExitCode = exception.ExitCode };
            }
        }

        public void EndOfStream(RecordContext context, IRecordSink sink)
        {
            try
            {
                transformer.EndOfStream(context, sink);
            }
            catch (VerbStoppedException exception)
            {
                throw new MillerStopException(exception.StandardErrorText, exception) { ExitCode = exception.ExitCode };
            }
        }
    }
}
