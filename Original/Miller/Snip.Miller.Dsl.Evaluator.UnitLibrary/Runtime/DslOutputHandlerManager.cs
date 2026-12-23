using Snip.StandardStreams;

namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// The output handlers of one redirected statement, one per target name, each opened at its first
/// write and all closed at end of stream in the order they opened (mlr 6.24.0's
/// <c>MultiOutputHandlerManager</c>, <c>pkg/output/file_output_handlers.go</c>).
/// </summary>
internal sealed class DslOutputHandlerManager
{
    private readonly DslRedirectKind kind;
    private readonly DslVerbEnvironment environment;
    private readonly IReadOnlyList<string> writerFlags;
    private readonly Dictionary<string, DslOutputHandler> handlersByTarget = new(StringComparer.Ordinal);
    private readonly List<DslOutputHandler> handlersInOpeningOrder = [];

    /// <summary>Initializes a new instance of the <see cref="DslOutputHandlerManager"/> class.</summary>
    /// <param name="kind">Where its handlers write.</param>
    /// <param name="environment">The seams.</param>
    /// <param name="writerFlags">The verb's own writer flags, for the record writers.</param>
    public DslOutputHandlerManager(DslRedirectKind kind, DslVerbEnvironment environment, IReadOnlyList<string> writerFlags)
    {
        this.kind = kind;
        this.environment = environment;
        this.writerFlags = writerFlags;
    }

    /// <summary>Writes text to a target, opening it first if need be.</summary>
    /// <param name="text">The text.</param>
    /// <param name="target">The file name or command.</param>
    public void WriteText(string text, string target) => this.HandlerFor(target).WriteText(text);

    /// <summary>Writes a record to a target, opening it first if need be.</summary>
    /// <param name="record">The record.</param>
    /// <param name="target">The file name or command.</param>
    /// <param name="flatten">Flattens a record for a format that wants it flat; <see langword="null"/> never flattens.</param>
    public void WriteRecord(MillerMap record, string target, Func<MillerMap, string, MillerMap>? flatten) =>
        this.HandlerFor(target).WriteRecord(record, flatten);

    /// <summary>Closes every handler, in the order they opened.</summary>
    /// <exception cref="DslRuntimeException">A handler cannot be closed.</exception>
    /// <exception cref="OutputReaderGoneException">The program reading standard output has gone, which ends the whole run.</exception>
    public void Close()
    {
        try
        {
            foreach (DslOutputHandler handler in this.handlersInOpeningOrder)
            {
                handler.Close();
            }
        }
        catch (IOException exception) when (exception is not OutputReaderGoneException)
        {
            throw new DslRuntimeException(exception.Message);
        }
        finally
        {
            this.handlersInOpeningOrder.Clear();
            this.handlersByTarget.Clear();
        }
    }

    private DslOutputHandler HandlerFor(string target)
    {
        if (!this.handlersByTarget.TryGetValue(target, out DslOutputHandler? handler))
        {
            handler = new DslOutputHandler(this.Open(target), this.MakeRecordWriter, this.CloseOutput);
            this.handlersByTarget.Add(target, handler);
            this.handlersInOpeningOrder.Add(handler);
        }

        return handler;
    }

    private TextWriter Open(string target)
    {
        try
        {
            return this.kind switch
            {
                DslRedirectKind.Write => this.environment.Redirects.Files.Open(target, append: false),
                DslRedirectKind.Append => this.environment.Redirects.Files.Open(target, append: true),
                DslRedirectKind.Pipe => this.StartPipe(target),
                _ => new StringWriter(),
            };
        }
        catch (IOException exception)
        {
            throw new DslRuntimeException(exception.Message);
        }
    }

    private TextWriter StartPipe(string command)
    {
        try
        {
            return this.environment.Redirects.Pipes.Start(command);
        }
        catch (IOException exception)
        {
            throw new IOException($"could not launch command \"{command}\" for pipe-to: {exception.Message}", exception);
        }
    }

    private IDslRecordWriter MakeRecordWriter()
    {
        try
        {
            return this.environment.Redirects.RecordWriters.Create(this.writerFlags);
        }
        catch (FormatException exception)
        {
            throw new DslRuntimeException(exception.Message);
        }
    }

    // A file or command is disposed; a standard stream's buffered text is written when the stream ends.
    private void CloseOutput(TextWriter output)
    {
        IDslTextOutput textOutput = this.environment.TextOutput;
        switch (this.kind)
        {
            case DslRedirectKind.StandardOutput:
                textOutput.WriteStandardOutputAheadOfRecords(output.ToString()!);
                break;
            case DslRedirectKind.StandardError:
                textOutput.WriteStandardError(output.ToString()!);
                break;
            default:
                output.Dispose();
                break;
        }
    }
}
