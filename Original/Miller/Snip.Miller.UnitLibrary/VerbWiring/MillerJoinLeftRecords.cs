using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Join;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// Reads <c>join</c>'s left file with the main input options and join's own left-file flags on top, as mlr 6.24.0
/// does, and decompressed as they say or as its name does. A file that cannot be opened or read stops the run at once (<c>mlr: open x: ...</c>), its output lost.
/// </summary>
/// <param name="options">The main options.</param>
/// <param name="opener">Opens the left file.</param>
/// <param name="readFile">Reads a file a main flag names.</param>
/// <param name="commentOutput">Where passed comments go.</param>
internal sealed class MillerJoinLeftRecords(MillerOptions options, MillerInputOpener opener, Func<string, MillerFileRead> readFile, TextWriter commentOutput) : IJoinLeftRecordSource
{
    /// <inheritdoc/>
    public IEnumerable<MillerMap> ReadLeftRecords(JoinLeftFile leftFile)
    {
        ArgumentNullException.ThrowIfNull(leftFile);
        MillerOptions leftOptions = MillerOptionsCopy.Of(options);
        for (int index = 0; index < leftFile.FormatFlags.Count;)
        {
            index = MillerMainFlags.Parse(leftFile.FormatFlags, index, leftOptions, readFile).End;
        }

        // The run has one type inference, which the last verb to name one decides (MillerRun), not this join.
        leftOptions.TypeInference = options.TypeInference;
        return this.Read(leftFile.FileName, leftOptions);
    }

    private IEnumerable<MillerMap> Read(string fileName, MillerOptions leftOptions)
    {
        IRecordReader reader = Stop(() => MillerRecordReaders.Create(leftOptions, new JsonListInput(), MillerFormatSettings.Columns(leftOptions.Reader), fileName));
        using TextReader input = Stop(() => opener.Open(fileName, leftOptions.Reader));
        using IEnumerator<MillerMap> records = Stop(() => MillerRecordReaders.Read(reader, input, commentOutput, fileName).GetEnumerator());
        while (Stop(records.MoveNext))
        {
            yield return records.Current;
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
            throw new MillerStopException(exception.Message + "\n");
        }
        catch (IOException exception)
        {
            throw new MillerStopException("mlr: " + exception.Message + "\n");
        }
    }
}
