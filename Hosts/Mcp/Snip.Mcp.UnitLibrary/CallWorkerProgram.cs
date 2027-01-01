using Snip.Command.Abstractions;

namespace Snip.Mcp;

/// <summary>What a worker process does: it reads one tool call, runs it, writes the answer and ends (ADR-0353).</summary>
public static class CallWorkerProgram
{
    /// <summary>The exit code of a worker that ran out of memory, which has not answered.</summary>
    public const int OutOfMemoryExitCode = 86;

    /// <summary>
    /// The exit code of such a worker when the garbage collector itself stopped it, at the breakpoint it makes at an allocation
    /// it cannot make (ADR-0577): off Windows the number of <c>SIGTRAP</c>.
    /// </summary>
    public const int OutOfMemorySignalExitCode = 5;

    /// <summary>The same on Windows: the status of a breakpoint nothing handles.</summary>
    public const int OutOfMemoryBreakpointStatus = unchecked((int)0x80000003);

    /// <summary>Answers one call.</summary>
    /// <param name="catalogue">Runs the call.</param>
    /// <param name="input">Gives the call.</param>
    /// <param name="output">Takes the answer.</param>
    /// <param name="prepare">
    /// Called before the command runs, with the server's process ID and the most bytes the heap may take. It must see to it that
    /// the process ends with <see cref="OutOfMemoryExitCode"/>, <see cref="OutOfMemorySignalExitCode"/> or
    /// <see cref="OutOfMemoryBreakpointStatus"/> as soon as any allocation fails, whoever catches the exception.
    /// </param>
    /// <returns>The exit code: 0, also when the server ended without a call.</returns>
    public static int Run(SnipToolCatalogue catalogue, Stream input, Stream output, Action<int, long> prepare)
    {
        ArgumentNullException.ThrowIfNull(catalogue);
        ArgumentNullException.ThrowIfNull(prepare);
        CallWorkerRequest request;
        try
        {
            request = CallWorkerMessages.ReadRequest(input);
        }
        catch (EndOfStreamException)
        {
            return SnipExitCodes.Success;
        }

        prepare(request.ServerProcessId, request.MemoryLimit);
        CallWorkerMessages.WriteAnswer(output, CallWorkerAnswer.Of(CallTool(catalogue, request)));
        return SnipExitCodes.Success;
    }

    private static SnipToolResult CallTool(SnipToolCatalogue catalogue, CallWorkerRequest request)
    {
        try
        {
            // Never null: the server calls only tools of the same catalogue. Not cancelled: the server ends the process.
            return catalogue.CallTool(request.ToolName, request.Arguments, CancellationToken.None)!;
        }
        catch (Exception exception)
        {
            return SnipToolResult.Failure(request.ToolName, $"the command failed with {exception.GetType().Name}: {exception.Message}");
        }
    }
}
