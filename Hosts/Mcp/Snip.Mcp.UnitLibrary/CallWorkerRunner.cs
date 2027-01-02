using System.ComponentModel;
using System.Globalization;
using System.Text.Json;

namespace Snip.Mcp;

/// <summary>
/// Runs each tool call in a worker process of its own, so that a call that runs out of memory or of stack ends its worker and
/// nothing else, and no call sees what another left behind (ADR-0353). A call that only waits is ended too (ADR-0459), as is
/// one that has not ended after <see cref="CallWait.LongestCallInHours"/> hours (ADR-0580). It answers no call while the
/// tools are switched off, nor once no worker could be started <see cref="FailuresBeforeOffLine"/> times in a row.
/// </summary>
/// <param name="budget">Shares out the memory of the calls in progress.</param>
/// <param name="workers">Gives each call its worker process.</param>
/// <param name="clock">Tells how long a call has waited.</param>
/// <param name="offSwitch">The switch that turns all tools off, if there is one to look at.</param>
public sealed class CallWorkerRunner(CallMemoryBudget budget, ReadyCallWorkers workers, TimeProvider clock, ToolsOffSwitch? offSwitch = null)
{
    /// <summary>After this many calls in a row without a worker to run them, the server stays off line until it is started again.</summary>
    public const int FailuresBeforeOffLine = 3;

    private const string HostWorks = "Everything else works as before, and so does snip at the command line.";

    private int _startFailures;

    /// <summary>Runs a call to its end, or ends it when it is cancelled, when its command has waited too long for something outside its process, or when it has run too long.</summary>
    /// <param name="toolName">A tool of the catalogue the worker serves.</param>
    /// <param name="arguments">The call's arguments object.</param>
    /// <param name="cancellationToken">Ends the worker, whatever its command is doing.</param>
    /// <returns>The command's whole answer, or an error that says why there is none; never a part of an answer.</returns>
    /// <exception cref="OperationCanceledException">The call was cancelled.</exception>
    public async Task<CallWorkerAnswer> CallAsync(string toolName, JsonElement arguments, CancellationToken cancellationToken)
    {
        if (offSwitch is { IsOff: true })
        {
            return Fail(toolName, $"not run, because snip-mcp is switched off by the file {offSwitch.FilePath}. {HostWorks} Delete the file to turn it on again.");
        }

        if (Volatile.Read(ref _startFailures) >= FailuresBeforeOffLine)
        {
            return Fail(toolName, $"not run, because snip-mcp is off line: the process that runs a command could not be started {FailuresBeforeOffLine} times in a row. {HostWorks} Update Snippy.Snip.Mcp or start the server again to try again.");
        }

        using CallMemoryShare? share = budget.TryTake();
        if (share is null)
        {
            return Fail(toolName, $"not started, because less than the {CallMemoryBudget.MinimumShare / (1024 * 1024)} MB a call is started with is left: too little memory is free, or the calls in progress may take the rest. Call again later, or when one of them has been answered.");
        }

        ICallWorker worker;
        try
        {
            worker = await workers.TakeAsync(share.Bytes);
            Volatile.Write(ref _startFailures, 0);
        }
        catch (Exception exception) when (exception is Win32Exception or IOException)
        {
            Interlocked.Increment(ref _startFailures);
            return Fail(toolName, $"not started, because the process that runs the command could not be: {exception.Message}");
        }

        using (worker)
        {
            try
            {
                return await AskAsync(worker, new CallWorkerRequest(Environment.ProcessId, share.Bytes, toolName, arguments), cancellationToken);
            }
            finally
            {
                // Before the share is free again.
                worker.End();
            }
        }
    }

    private async Task<CallWorkerAnswer> AskAsync(ICallWorker worker, CallWorkerRequest request, CancellationToken cancellationToken)
    {
        // On a thread of its own. Reading a process's output blocks a thread on Windows, and calls that take long would leave the
        // server's thread pool none to answer pings, cancellations and other calls with. The thread ends when the worker does.
        Task<CallWorkerAnswer> asking = Task.Factory.StartNew(() => Ask(worker, request), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        CallWait wait = new();
        while (true)
        {
            try
            {
                return await asking.WaitAsync(CallWait.SamplePeriod, clock, cancellationToken);
            }
            catch (TimeoutException)
            {
                if (wait.HasLastedTooLong(worker.ProcessorTime))
                {
                    return Fail(request.ToolName, $"stopped, because the command did nothing but wait for {CallWait.LimitInSeconds} seconds. Most likely a file it was to read is a pipe that nothing writes to, a terminal or another device, or is on a network drive that does not answer. None of its output is returned. Name a regular file, pass the text as standardInput, or run snip at the command line, which waits.");
                }

                if (wait.HasRunTooLong)
                {
                    return Fail(request.ToolName, $"stopped, because the command had not ended after {CallWait.LongestCallInHours} hours. None of its output is returned. Ask for less, or run snip at the command line, which has no such limit.");
                }
            }
        }
    }

    private static CallWorkerAnswer Ask(ICallWorker worker, CallWorkerRequest request)
    {
        try
        {
            CallWorkerMessages.WriteRequest(worker.Input, request);
            worker.Input.Close();
            return CallWorkerMessages.ReadAnswer(worker.Output);
        }
        catch (IOException)
        {
            // Its end of a pipe is closed, so the worker has ended or is ending.
            return Fail(request.ToolName, DescribeEnd(worker.WaitForExit(), request.MemoryLimit));
        }
    }

    private static string DescribeEnd(int exitCode, long memoryLimit)
    {
        long megabytes = memoryLimit / (1024 * 1024);
        string reason = exitCode is CallWorkerProgram.OutOfMemoryExitCode or CallWorkerProgram.OutOfMemorySignalExitCode or CallWorkerProgram.OutOfMemoryBreakpointStatus
            ? string.Create(CultureInfo.InvariantCulture, $"stopped, because the command needed more memory than the {megabytes:N0} MB this call was allowed, or than the computer had free.")
            : string.Create(CultureInfo.InvariantCulture, $"stopped, because the process that ran the command ended with code {exitCode} (0x{exitCode:X}) before it answered. Most likely its input or its program is nested too deeply, or it needed more memory than the {megabytes:N0} MB this call was allowed.");
        return $"{reason} None of its output is returned. Ask for less, such as a smaller file, fewer records or a program that does not hold them all at once, make fewer calls at the same time, or run snip at the command line.";
    }

    private static CallWorkerAnswer Fail(string toolName, string reason) => CallWorkerAnswer.Of(SnipToolResult.Failure(toolName, reason));
}
