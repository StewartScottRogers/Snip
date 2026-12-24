using Snip.StandardStreams;

namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// One open redirect target: a file, a command or a buffered standard stream (mlr 6.24.0's
/// <c>FileOutputHandler</c>, <c>pkg/output/file_output_handlers.go</c>). Text is written as it comes;
/// records go through a record writer made at the first record, whose end of stream is written when
/// the handler closes.
/// </summary>
/// <param name="output">Where the handler writes.</param>
/// <param name="makeRecordWriter">Makes the record writer, at the first record.</param>
/// <param name="close">Closes <paramref name="output"/>.</param>
internal sealed class DslOutputHandler(TextWriter output, Func<IDslRecordWriter> makeRecordWriter, Action<TextWriter> close)
{
    private IDslRecordWriter? recordWriter;
    private string? failure;

    /// <summary>Writes text.</summary>
    /// <param name="text">The text.</param>
    public void WriteText(string text) => output.Write(text);

    /// <summary>
    /// Writes a record, flattening it first when <paramref name="flatten"/> says to and the format wants it flat. A failed write is kept for
    /// <see cref="Close"/> and ends the writing, as in mlr, whose record writers find it out then.
    /// </summary>
    /// <param name="record">The record.</param>
    /// <param name="flatten">Flattens a record's nested values with the format's separator; <see langword="null"/> writes it as it is.</param>
    public void WriteRecord(MillerMap record, Func<MillerMap, string, MillerMap>? flatten)
    {
        IDslRecordWriter writer = this.recordWriter ??= makeRecordWriter();
        if (this.failure is not null)
        {
            return;
        }

        string? separator = writer.FlattenSeparator;
        MillerMap written = flatten is null || separator is null ? record : flatten(record, separator);
        this.Attempt(() => writer.WriteRecord(written, output));
    }

    /// <summary>Ends the record stream, if records were written, and closes the output, also after a failure.</summary>
    /// <returns>Why not everything was written, or <see langword="null"/> when it was.</returns>
    public string? Close()
    {
        if (this.failure is null && this.recordWriter is not null)
        {
            this.Attempt(() => this.recordWriter.EndOfStream(output));
        }

        this.Attempt(() => close(output));
        return this.failure;
    }

    private void Attempt(Action write)
    {
        try
        {
            write();
        }
        catch (IOException exception) when (exception is not OutputReaderGoneException)
        {
            this.failure ??= exception.Message;
        }
    }
}
