using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Csv;
using Snip.Miller.Formats.Pprint;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Formats.Tsv;
using Snip.Miller.Options;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// Decides when an input is read no further because <c>head</c> ignores every further record. mlr 6.24.0 stops some batches after <c>head</c>
/// is done, how many differing from run to run, and the verbs around <c>head</c> can tell: <c>put</c> counts the records in an <c>end</c> block or writes them with
/// <c>tee &gt;</c>. Here <see cref="RecordsReadOn"/> more are always read, so that nothing is lost that mlr gives reliably (ADR-0345).
/// Each <c>head</c> that is done stops one input, and the next is read; for CSV, CSV-lite, TSV and PPRINT without bars it ends the reading of all of them (measured).
/// A command's output is read no further than that either, and for a limited time (<see cref="HeadLimitedCommandOutput"/>).
/// </summary>
/// <param name="options">The main options.</param>
/// <param name="chain">The verb chain.</param>
internal sealed class MillerEarlyStop(MillerOptions options, MillerChain chain)
{
    /// <summary>How many records are read after the batch in which <c>head</c> was done.</summary>
    internal const long RecordsReadOn = 10_000;

    /// <summary>For each <c>head</c> that is done and has stopped no input yet, the number of the record at which that was noted.</summary>
    private readonly Queue<long> pending = [];

    private int noted;
    private long lostLines;

    /// <summary>Gets a value indicating whether the inputs after the one that was stopped are not read either.</summary>
    public bool EndsEveryInput { get; private set; }

    /// <summary>Notes, after a whole batch, each <c>head</c> that has become done.</summary>
    /// <param name="recordNumber">The number of the batch's last record, over all inputs.</param>
    public void NoteDoneVerbs(long recordNumber)
    {
        for (; this.noted < chain.VerbsIgnoringFurtherRecords; this.noted++)
        {
            this.pending.Enqueue(recordNumber + this.lostLines);
        }
    }

    /// <summary>Counts a batch of lines that ended in a row that could not be read as records read on, so that an input of nothing but such rows is stopped too.</summary>
    public void NoteLostBatch() => this.lostLines += Math.Min(options.Reader.RecordsPerBatch, RecordsReadOn);

    /// <summary>
    /// Tells, after a whole batch of an input or one that was lost, whether the rest of that input is left unread. Never one that holds a list of records, which mlr has read
    /// whole by then, and never a file that <c>-I</c> rewrites.
    /// </summary>
    /// <param name="reader">The input's reader.</param>
    /// <param name="recordNumber">The number of the batch's last record, over all inputs.</param>
    /// <returns>Whether it is.</returns>
    public bool StopsInput(IRecordReader reader, long recordNumber)
    {
        if (options.DoInPlace
            || reader is IListReadingRecordReader { HasReadList: true }
            || !this.pending.TryPeek(out long notedAt)
            || recordNumber + this.lostLines - notedAt < RecordsReadOn)
        {
            return false;
        }

        this.pending.Dequeue();
        this.EndsEveryInput = this.StopEndsEveryInput(reader);
        return true;
    }

    private bool StopEndsEveryInput(IRecordReader reader) =>
        reader is CsvRecordReader or CsvLiteRecordReader or TsvRecordReader
        || (reader is PprintRecordReader && !options.Reader.BarredPprintInput);
}
