using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Reads <c>join</c>'s left file with the main input options and join's own left-file flags on top, as mlr 6.24.0
/// does, and decompressed as they say or as its name does. A file that cannot be opened or read (<c>mlr: open x: ...</c>) ends the verbs after <c>join</c> and then the run; the output before it is kept.
/// Comments passed from the left file are dropped, as mlr drops them; its <c>join -s</c> crashes on them instead (ADR-0323).
/// </summary>
/// <param name="options">The main options.</param>
/// <param name="opener">Opens the left file.</param>
/// <param name="readFile">Reads a file a main flag names.</param>
internal sealed class MillerJoinLeftRecords(MillerOptions options, MillerInputOpener opener, Func<string, MillerFileRead> readFile) : IJoinLeftRecordSource
{
    /// <summary>Whether <c>skip-trivial-records</c> comes before this <c>join</c>: mlr copies its reader options as it builds the join, so one that comes later reaches only the main input (measured).</summary>
    private readonly bool skipTrivialRecords = options.Reader.SkipTrivialRecords;

    /// <inheritdoc/>
    public IEnumerable<JoinLeftRecord> ReadLeftRecords(JoinLeftFile leftFile)
    {
        ArgumentNullException.ThrowIfNull(leftFile);
        MillerOptions leftOptions = MillerOptionsCopy.Of(options);
        for (int index = 0; index < leftFile.FormatFlags.Count;)
        {
            index = MillerMainFlags.Parse(leftFile.FormatFlags, index, leftOptions, readFile).End;
        }

        // The run has one type inference, which the last verb to name one decides (MillerRun), not this join.
        leftOptions.TypeInference = options.TypeInference;
        leftOptions.Reader.SkipTrivialRecords = this.skipTrivialRecords;
        return this.Read(leftFile.FileName, leftOptions);
    }

    private IEnumerable<JoinLeftRecord> Read(string fileName, MillerOptions leftOptions)
    {
        IRecordReader reader = Stop(() => MillerRecordReaders.Create(leftOptions, new JsonListInput(), MillerFormatSettings.Columns(leftOptions.Reader), fileName));
        using TextReader input = Stop(() => opener.Open(fileName, leftOptions.Reader));
        using IEnumerator<MillerMap> records = Stop(() => MillerRecordReaders.Read(reader, input, TextWriter.Null, fileName).GetEnumerator());
        while (Stop(records.MoveNext))
        {
            yield return new JoinLeftRecord(records.Current, (reader as IHeaderRecordReader)?.HeaderFieldNames);
        }
    }

    private static T Stop<T>(Func<T> step)
    {
        try
        {
            return step();
        }
        catch (MillerFormatException exception)
        {
            throw new MillerStopException(exception.Message + "\n") { EndsLaterVerbs = !exception.StopsTheRunAtOnce };
        }
        catch (IOException exception)
        {
            throw new MillerStopException("mlr: " + exception.Message + "\n") { EndsLaterVerbs = true };
        }
    }
}
