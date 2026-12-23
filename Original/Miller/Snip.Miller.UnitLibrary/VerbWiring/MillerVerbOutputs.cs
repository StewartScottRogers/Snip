using Snip.Miller.Dsl.Evaluator;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Options;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Output;

namespace Snip.Miller.VerbWiring;

/// <summary>
/// What <c>tee</c> and <c>split</c> write to: the files, commands and record writers <c>put</c>'s redirects use, with the
/// verb's own main flags applied over the main options. The files and commands ask <c>SideEffectGate</c> themselves.
/// </summary>
internal sealed class MillerVerbOutputs : IVerbOutputs
{
    private const string NoShellVariable = "MLR_NO_SHELL";

    private readonly MillerVerbSeams seams;
    private readonly IReadOnlyList<string> writerFlags;
    private readonly bool commandsAreDisabled;

    /// <summary>Initializes a new instance of the <see cref="MillerVerbOutputs"/> class.</summary>
    /// <param name="seams">The main options and what the verbs read and write.</param>
    /// <param name="writerFlags">The main flags the verb took, which parsed well before.</param>
    public MillerVerbOutputs(MillerVerbSeams seams, IReadOnlyList<string> writerFlags)
    {
        this.seams = seams;
        this.writerFlags = writerFlags;
        MillerOptions options = MillerOptionsCopy.Of(seams.Options);
        for (int index = 0; index < writerFlags.Count;)
        {
            index = MillerMainFlags.Parse(writerFlags, index, options, seams.ReadFile).End;
        }

        this.FormatName = options.Writer.OutputFileFormat;
        this.commandsAreDisabled = options.NoShell || seams.Options.NoShell || !string.IsNullOrEmpty(seams.Dsl.EnvironmentVariables.Get(NoShellVariable));
    }

    /// <inheritdoc/>
    public string FormatName { get; }

    /// <inheritdoc/>
    public IVerbRecordOutput OpenFile(string path, bool append) => this.Records(this.seams.Files.Open(path, append));

    /// <inheritdoc/>
    public IVerbRecordOutput StartCommand(string command)
    {
        try
        {
            return this.commandsAreDisabled
                ? throw new IOException("piped redirects are disabled by --no-shell / MLR_NO_SHELL")
                : this.Records(this.seams.Dsl.Redirects.Pipes.Start(command));
        }
        catch (IOException exception)
        {
            throw new IOException($"could not launch command \"{command}\" for pipe-to: {exception.Message}", exception);
        }
    }

    /// <inheritdoc/>
    public void CreateFolder(string path) => this.seams.Files.CreateDirectory(path);

    private RecordOutput Records(TextWriter output) =>
        new(output, () => this.seams.Dsl.Redirects.RecordWriters.Create(this.writerFlags), this.seams.StandardError);

    /// <summary>One open file or command. Its record writer is made at the first record, so without one nothing is written.</summary>
    private sealed class RecordOutput(TextWriter output, Func<IDslRecordWriter> makeWriter, TextWriter standardError) : IVerbRecordOutput
    {
        private const string Prefix = "mlr: ";
        private const string DataError = "exiting due to data error";

        private IDslRecordWriter? writer;
        private string? failure;

        public void Write(MillerMap record)
        {
            this.writer ??= this.MakeWriter();
            this.Attempt(() => this.writer.WriteRecord(record, output));
        }

        public void Close()
        {
            this.Attempt(() => this.writer?.EndOfStream(output));
            this.Attempt(output.Dispose, evenAfterFailure: true);
            if (this.failure is not null)
            {
                throw new IOException(this.failure);
            }
        }

        private IDslRecordWriter MakeWriter()
        {
            try
            {
                return makeWriter();
            }
            catch (FormatException exception)
            {
                throw new FormatException(exception.Message.Replace(Prefix, string.Empty, StringComparison.Ordinal), exception);
            }
        }

        /// <summary>Writes, keeping the first failure for <see cref="Close"/>. mlr says at once what is wrong with a record.</summary>
        private void Attempt(Action write, bool evenAfterFailure = false)
        {
            if (this.failure is not null && !evenAfterFailure)
            {
                return;
            }

            try
            {
                write();
            }
            catch (MillerFormatException exception)
            {
                standardError.Write(exception.Message.Replace("\n" + Prefix + DataError, string.Empty, StringComparison.Ordinal) + "\n");
                this.failure = DataError;
            }
            catch (IOException exception)
            {
                this.failure ??= exception.Message;
            }
        }
    }
}
