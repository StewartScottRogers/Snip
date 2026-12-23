namespace Snip.Miller.Verbs.Output;

/// <summary><c>split -n</c>: a new file after each so many records, one open at a time.</summary>
/// <param name="outputs">Opens the files.</param>
/// <param name="names">Names the files.</param>
/// <param name="recordsPerFile">The most records of a file; with a negative number the file numbers go down from 1, as in mlr.</param>
/// <param name="append">Whether files that exist are appended to.</param>
internal sealed class SplitBySizeWriter(IVerbOutputs outputs, SplitFileNames names, long recordsPerFile, bool append) : ISplitWriter
{
    private IVerbRecordOutput? file;
    private long fileNumber;
    private long recordsSeen;

    /// <inheritdoc/>
    public void Write(MillerMap record)
    {
        long number = 1 + (this.recordsSeen++ / SplitCount.NotZero(recordsPerFile));
        if (this.file is null || number != this.fileNumber)
        {
            this.file?.Close();
            this.file = outputs.OpenFile(names.OfNumber(number), append);
            this.fileNumber = number;
        }

        this.file.Write(record);
    }

    /// <inheritdoc/>
    public void Close()
    {
        try
        {
            this.file?.Close();
        }
        catch (IOException exception)
        {
            throw new OutputVerbStoppedException($"mlr: {exception.Message}\n", exception);
        }
    }
}
