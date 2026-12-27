using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// Reads the lines of one input (for CSV its rows) in batches, so that a row that cannot be read loses only the rest of its batch, as in
/// mlr 6.24.0: the records before it in the batch are given, and the next batch is read under the same header. A batch counts every line, the header and
/// comments included. Lines that are lost are not looked at, so a comment, a new header or an error among them does nothing, and a reader that numbers its lines leaves them out.
/// Only a count is kept, whatever the size of a batch.
/// </summary>
/// <param name="options">The size of a batch and what follows an error.</param>
internal sealed class LineBatches(RecordReaderOptions options)
{
    private long lines;
    private bool losesLines;

    /// <summary>Gets a value indicating whether the next line is lost: there was an error in its batch.</summary>
    public bool LosesNextLine => this.losesLines && this.lines < options.RecordsPerBatch;

    /// <summary>Reads the records of the lines, lazily.</summary>
    /// <typeparam name="TLine">What the format takes for a line.</typeparam>
    /// <param name="input">The lines. An error met while getting one ends the input.</param>
    /// <param name="readLine">Gives a line's record, or <see langword="null"/> when it holds none.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">A row could not be read and <see cref="RecordReaderOptions.GoesOnAfterRowError"/> did not say to go on.</exception>
    public IEnumerable<MillerMap> ReadRecords<TLine>(IEnumerable<TLine> input, Func<TLine, MillerMap?> readLine)
    {
        foreach (TLine line in input)
        {
            MillerMap? record = this.TakesLine() ? this.ReadOrLoseBatch(line, readLine) : null;
            if (record is not null)
            {
                yield return record;
            }
        }
    }

    private bool TakesLine()
    {
        bool isTaken = !this.LosesNextLine;
        if (this.lines >= options.RecordsPerBatch)
        {
            this.lines = 0;
            this.losesLines = false;
        }

        this.lines++;
        return isTaken;
    }

    private MillerMap? ReadOrLoseBatch<TLine>(TLine line, Func<TLine, MillerMap?> readLine)
    {
        try
        {
            return readLine(line);
        }
        catch (MillerFormatException exception) when (!exception.StopsTheRunAtOnce && options.GoesOnAfterRowError is not null)
        {
            if (!options.GoesOnAfterRowError(exception))
            {
                throw;
            }

            this.losesLines = true;
            return null;
        }
    }
}
