namespace Snip.Mcp;

/// <summary>A worker that is no process: it runs a program over buffers when its answer is first read.</summary>
internal sealed class InProcessCallWorker : ICallWorker
{
    private readonly MemoryStream _input = new();
    private readonly AnswerStream _output;

    /// <param name="program">Reads the call, writes the answer and returns the exit code.</param>
    public InProcessCallWorker(Func<Stream, Stream, int> program) =>
        _output = new AnswerStream(answer => ExitCode = program(new MemoryStream(_input.ToArray()), answer));

    /// <summary>Gets a worker that runs the real program, with commands and without limits.</summary>
    public static InProcessCallWorker Serving(SnipToolCatalogue catalogue) =>
        new((input, output) => CallWorkerProgram.Run(catalogue, input, output, (_, _) => { }));

    public int ExitCode { get; private set; }

    public bool IsEnded { get; private set; }

    public bool HasEnded { get; init; }

    public bool IsDisposed { get; private set; }

    /// <summary>Gets what tells the processor time each time it is asked for: that of this process, in which the program runs, unless a test says otherwise.</summary>
    public Func<TimeSpan> MeasureProcessorTime { get; init; } = () => Environment.CpuUsage.TotalTime;

    public TimeSpan ProcessorTime => MeasureProcessorTime();

    public Action OnEnd { get; init; } = () => { };

    public Stream Input => _input;

    public Stream Output => _output;

    public int WaitForExit() => ExitCode;

    public void End()
    {
        IsEnded = true;
        OnEnd();
    }

    public void Dispose() => IsDisposed = true;

    private sealed class AnswerStream(Action<Stream> run) : MemoryStream
    {
        private bool _hasRun;

        public override int Read(Span<byte> buffer)
        {
            if (!_hasRun)
            {
                _hasRun = true;
                run(this);
                Position = 0;
            }

            // One byte at a time, as a pipe may give them.
            return base.Read(buffer[..Math.Min(1, buffer.Length)]);
        }
    }
}
