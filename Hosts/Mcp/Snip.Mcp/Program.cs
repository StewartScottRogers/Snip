using System.Diagnostics.CodeAnalysis;
using Snip.Composition;
using Snip.Mcp.Protocol;
using Snip.ProgramStart;

namespace Snip.Mcp;

/// <summary>The <c>snip-mcp</c> executable: the server, and the worker process the server starts for each tool call (ADR-0353).</summary>
[ExcludeFromCodeCoverage(Justification = "Serves the process's real standard streams, which a unit test cannot replace; Snip.Mcp.IntegrationTests runs it (ADR-0010).")]
public static class Program
{
    /// <summary>Serves Snip's commands as MCP tools over standard input and output until the input ends, or answers one call as a worker.</summary>
    /// <param name="arguments"><see cref="CallWorkerProcess.WorkerArgument"/> for a worker; anything else is ignored.</param>
    /// <returns>A task whose result is the exit code.</returns>
    public static Task<int> Main(string[] arguments)
    {
        ChildExitSignal.StopIgnoring();
        Stream input = System.Console.OpenStandardInput();
        Stream output = System.Console.OpenStandardOutput();
        if (arguments is [CallWorkerProcess.WorkerArgument, ..])
        {
            CallWorkerProcess.RestoreEnvironment(arguments);
            return Task.FromResult(CallWorkerProgram.Run(new SnipToolCatalogue(CommandCatalogue.AllWithoutSideEffects), input, output, CallWorkerLimits.Apply));
        }

        CallMemoryBudget budget = new(FreeMemory.Measure, McpServer.MaximumCallsInProgress);
        // The runtime of macOS reads a heap limit only when its process starts (ADR-0580).
        ReadyCallWorkers workers = OperatingSystem.IsMacOS()
            ? new(CallWorkerProcess.StartWithLimit)
            : new(CallWorkerProcess.Start);
        workers.Prepare();
        ToolsOffSwitch offSwitch = new(Environment.GetEnvironmentVariable, Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), File.Exists);
        CallWorkerRunner runner = new(budget, workers, TimeProvider.System, offSwitch);
        return SnipMcpHost.RunAsync(input, output, System.Console.Error, runner, CancellationToken.None);
    }
}
