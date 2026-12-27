namespace Snip.Mcp;

/// <summary>A process of its own that runs <see cref="CallWorkerProgram"/> for one tool call.</summary>
public interface ICallWorker : IDisposable
{
    /// <summary>Gets the stream that takes the call. A write may block its thread.</summary>
    Stream Input { get; }

    /// <summary>Gets the stream that gives the answer, and ends when the process does. A read may block its thread.</summary>
    Stream Output { get; }

    /// <summary>Gets a value indicating whether the process has ended.</summary>
    bool HasEnded { get; }

    /// <summary>Gets the processor time the process has used on all its threads, or <see cref="TimeSpan.Zero"/> when it has ended.</summary>
    TimeSpan ProcessorTime { get; }

    /// <summary>Blocks until the process has ended.</summary>
    /// <returns>Its exit code.</returns>
    int WaitForExit();

    /// <summary>Ends the process if it still runs, and waits until its memory is free.</summary>
    void End();
}
