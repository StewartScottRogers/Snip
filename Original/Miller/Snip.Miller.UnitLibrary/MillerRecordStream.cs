using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.TopLevelLists;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Stats;
using Snip.StandardStreams;

namespace Snip.Miller;

/// <summary>
/// Runs the record stream as mlr 6.24.0 does: each input in order (standard input when no file is named, none with
/// <c>-n</c>, or records generated for <c>--igen</c>) through the chain to the writer, output held a batch of records at a time. Generating stops
/// after a full batch when a verb such as <c>head</c> ignores every further record; an input that is read stops some batches later (<see cref="MillerEarlyStop"/>). An input that cannot be
/// opened or read stops at its error, while a row of the wrong length loses the rest of its batch of lines only (ADR-0455); the other inputs are still read, the stream ends as usual and the last such
/// error is reported, exit 1 (measured). A verb or DSL failure stops at once, losing the batch in flight, except a DSL
/// statement's error, after which the writer still ends its output. After <c>tee</c>, <c>split</c> or <c>join</c>'s
/// left file fails, the verbs after it end first too. A passed comment goes to the held output in its place among the records. When a <c>tee</c> or <c>split</c> comes before the failure, the batch is read to its end first, for its file. A writer failure keeps what was written.
/// </summary>
/// <param name="options">The main options.</param>
/// <param name="opener">Opens the inputs.</param>
/// <param name="standardInput">Standard input.</param>
/// <param name="output">Standard output and standard error.</param>
/// <param name="jsonList">Where the JSON reader marks a top-level array, shared with the writer.</param>
internal sealed class MillerRecordStream(MillerOptions options, MillerInputOpener opener, TextReader standardInput, MillerOutput output, JsonListInput jsonList)
{
    private const string StandardInputName = "(stdin)";

    private readonly FixedWidthColumns? columns = MillerFormatSettings.Columns(options.Reader);

    private string? readError;

    /// <summary>Gets the style of the records at the end of the chain, which passed comments take their control characters as text from.</summary>
    public FieldTextStyle FieldText { get; init; } = FieldTextStyle.Unchanged;

    /// <summary>Runs the stream.</summary>
    /// <param name="chain">The verb chain.</param>
    /// <param name="writer">The record writer at its end.</param>
    /// <returns>The exit code.</returns>
    public int Run(MillerChain chain, IRecordWriter writer)
    {
        try
        {
            chain.End(this.SendInputs(chain, new MillerEarlyStop(options, chain)));
            this.EndWriter(writer);
            return this.Stop(this.readError is null ? string.Empty : this.readError + "\n", this.readError is null ? 0 : 1, keepOutput: true);
        }
        catch (MillerDslException exception) when (exception.WritesEarlierOutput)
        {
            this.EndWriter(writer);
            return this.Stop(exception.StandardErrorText, exception.ExitCode, keepOutput: true);
        }
        catch (MillerDslException exception)
        {
            return this.Stop(exception.StandardErrorText, exception.ExitCode, keepOutput: false);
        }
        catch (VerbRuntimeException exception)
        {
            return this.Stop(exception.StandardErrorText, exception.ExitCode, keepOutput: false);
        }
        catch (MillerStopException exception) when (exception.EndsLaterVerbs)
        {
            MillerStopException reported = this.EndAfterFailedVerb(chain, writer, exception);
            return this.Stop(reported.StandardErrorText, reported.ExitCode, keepOutput: true);
        }
        catch (MillerStopException exception) when (exception.IsDataError)
        {
            return this.Stop(exception.StandardErrorText, exception.ExitCode, keepOutput: true);
        }
        catch (MillerStopException exception)
        {
            return this.Stop(exception.StandardErrorText, exception.ExitCode, keepOutput: false);
        }
        catch (Exception exception) when (exception is MillerTextTooLongException or MillerAbsentTextException)
        {
            return this.Stop(exception.Message + "\n", 1, keepOutput: false);
        }
        catch (MillerFormatException exception)
        {
            return this.Stop(exception.Message + "\n", 1, keepOutput: !exception.StopsTheRunAtOnce);
        }
    }

    /// <summary>Lets the verbs after the failed one, then the writer, end the stream. The first failure is the one mlr reports, so one here is dropped, unless the
    /// writer has stopped at a record: mlr then mostly ends before it closes the verb's file.</summary>
    private MillerStopException EndAfterFailedVerb(MillerChain chain, IRecordWriter writer, MillerStopException first)
    {
        try
        {
            chain.EndAfterFailedVerb();
            this.EndWriter(writer);
        }
        catch (MillerStopException exception) when (exception.IsDataError)
        {
            return exception;
        }
        catch (Exception exception) when (MillerChain.EndsTheRun(exception))
        {
            // What was written before it is kept.
        }

        return first;
    }

    /// <summary>Lets the writer end the output. The verbs have ended, and no writer fails in a way that loses the output here, so nothing is held any longer.</summary>
    private void EndWriter(IRecordWriter writer)
    {
        output.Held.StopHolding();
        writer.EndOfStream(output.Held);
    }

    private int Stop(string standardError, int exitCode, bool keepOutput)
    {
        if (keepOutput)
        {
            output.WriteHeld();
        }
        else
        {
            output.DropHeld();
        }

        output.Error.Write(standardError);
        return exitCode;
    }

    private RecordContext SendInputs(MillerChain chain, MillerEarlyStop earlyStop)
    {
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = StandardInputName, FileNumber = 0 };
        if (options.Reader.InputFileFormat == GenRecordReader.FormatName)
        {
            return this.Send(chain, earlyStop, context with { FileName = GenRecordReader.InputName, FileNumber = 1 }, TextReader.Null);
        }

        if (options.NoInput)
        {
            return context;
        }

        if (options.FileNames.Count == 0)
        {
            return this.SendOpened(chain, earlyStop, context, context with { FileNumber = 1 }, () => opener.OpenStandardInput(standardInput, options.Reader));
        }

        foreach (string fileName in options.FileNames.TakeWhile(_ => !chain.HasFailed && !earlyStop.EndsEveryInput))
        {
            RecordContext next = context with { FileName = fileName, FileNumber = context.FileNumber + 1, FileRecordNumber = 0 };
            context = this.SendOpened(chain, earlyStop, context, next, () => opener.Open(fileName, options.Reader));
        }

        return context;
    }

    /// <summary>Opens an input and sends its records. One that does not open leaves the context as it was, as in mlr (measured).</summary>
    private RecordContext SendOpened(MillerChain chain, MillerEarlyStop earlyStop, RecordContext before, RecordContext context, Func<TextReader> open)
    {
        TextReader input;
        try
        {
            input = open();
        }
        catch (IOException exception)
        {
            this.readError = "mlr: " + exception.Message;
            return before;
        }

        // Standard input is the caller's to close.
        using (ReferenceEquals(input, standardInput) ? null : input)
        {
            return this.Send(chain, earlyStop, context, input);
        }
    }

    private RecordContext Send(MillerChain chain, MillerEarlyStop earlyStop, RecordContext context, TextReader input)
    {
        IRecordReader reader = null!;
        reader = MillerRecordReaders.Create(options, jsonList, this.columns, context.FileName, error => this.GoesOnAfterRowError(error, chain, earlyStop, reader, context.RecordNumber));
        long batchSize = Math.Max(1, options.Reader.RecordsPerBatch);
        using MillerPassedCommentOutput comments = new(output, chain) { FieldText = this.FieldText };
        using IEnumerator<MillerMap> records = MillerRecordReaders.Read(reader, input, comments, context.FileName).GetEnumerator();
        while (this.TryRead(records))
        {
            context = context with { RecordNumber = context.RecordNumber + 1, FileRecordNumber = context.FileRecordNumber + 1, HeaderFieldNames = HeaderReadLast(reader, context) };
            chain.Send(records.Current, context);
            if (context.RecordNumber % batchSize == 0)
            {
                chain.ThrowDataError();
                output.WriteHeld();
                earlyStop.NoteDoneVerbs(context.RecordNumber);
                if (IsReadNoFurther(reader, chain))
                {
                    break;
                }
            }

            if (context.FileRecordNumber % batchSize == 0 && earlyStop.StopsInput(reader, context.RecordNumber))
            {
                break;
            }
        }

        return AtEndOfInput(reader, context);
    }

    /// <summary>
    /// Gives the context an input leaves: a header line without records counts at the end of the stream, while an empty input leaves the header before it, and records lost to an error
    /// count as read.
    /// </summary>
    private static RecordContext AtEndOfInput(IRecordReader reader, RecordContext context)
    {
        int lost = (reader as IListReadingRecordReader)?.LostRecordCount ?? 0;
        return context with { RecordNumber = context.RecordNumber + lost, FileRecordNumber = context.FileRecordNumber + lost, HeaderFieldNames = HeaderReadLast(reader, context) };
    }

    /// <summary>
    /// Takes the error of a row the reader cannot read, of which only the last is kept, and tells whether the reader goes on with the next batch of lines. The batch ends here, so its output
    /// is written now: many such rows must not hold back what was read before them.
    /// </summary>
    private bool GoesOnAfterRowError(MillerFormatException error, MillerChain chain, MillerEarlyStop earlyStop, IRecordReader reader, long recordNumber)
    {
        this.readError = error.Message;
        chain.ThrowDataError();
        if (chain.HasFailed)
        {
            return false;
        }

        output.WriteHeld();
        earlyStop.NoteLostBatch();
        earlyStop.NoteDoneVerbs(recordNumber);
        return !earlyStop.StopsInput(reader, recordNumber);
    }

    /// <summary>Gives the last header line the reader has read, or while it has read none, the header the context already has.</summary>
    private static IReadOnlyList<string>? HeaderReadLast(IRecordReader reader, RecordContext context) =>
        (reader as IHeaderRecordReader)?.HeaderFieldNames ?? context.HeaderFieldNames;

    /// <summary>Tells, after a whole batch, whether the rest of the input is left unread.</summary>
    private static bool IsReadNoFurther(IRecordReader reader, MillerChain chain) =>
        chain.HasFailed || (reader is GenRecordReader && chain.IgnoresFurtherRecords);

    private bool TryRead(IEnumerator<MillerMap> records)
    {
        try
        {
            return records.MoveNext();
        }
        catch (MillerFormatException exception) when (!exception.StopsTheRunAtOnce)
        {
            this.readError = exception.Message;
            return false;
        }
        catch (CommandOutputLeftException)
        {
            return false;
        }
        catch (IOException exception) when (exception is not OutputReaderGoneException)
        {
            // JSON alone: the other readers take an input that fails as it is read for one that has ended, as mlr's do, or word the failure themselves.
            this.readError = "mlr: " + exception.Message;
            return false;
        }
    }
}
