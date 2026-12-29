using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace Snip.Mcp;

/// <summary>
/// The garbage collector itself ends a call's worker at its first failed allocation (ADR-0577). Without that, a worker at its
/// limit could collect for minutes or for ever, because the runtime allocates before it tells anything of the failure, and
/// <c>SnipMcp_OrdinaryCallsBesideOnesThatHoldTooMuch_AnswerInFull</c> then got no answer to one call.
/// </summary>
[TestClass]
public sealed class SnipMcpServerMemoryLimitTests
{
    private const string BreakOnOutOfMemory = "DOTNET_GCBreakOnOOM";

    // Without it the runtime of macOS takes the breakpoint itself, and the worker did not end (ADR-0580).
    private const string MachExceptionMode = "PAL_MachExceptionMode";

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task SnipMcp_Worker_IsStartedToBreakAtItsFirstFailedAllocation()
    {
        if (!OperatingSystem.IsLinux())
        {
            Assert.Inconclusive("Only Linux shows the environment a process was started with.");
        }

        using McpServerProcess server = McpServerProcess.Start(TestContext.CancellationToken);
        await server.RequestAsync(McpServerProcess.CreateJsonCall(1, """{"arguments":["-n","1"]}"""));

        // The next call's worker is started while this one is answered.
        string[] environment;
        while ((environment = await ReadChildEnvironmentAsync(server.Process.Id)).Length == 0)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.CancellationToken);
        }

        CollectionAssert.Contains(environment, $"{BreakOnOutOfMemory}=1");
        CollectionAssert.Contains(environment, $"{MachExceptionMode}=2");
        Assert.AreEqual(0, await server.EndInputAsync());
    }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(120_000, CooperativeCancellation = true)]
    [DataRow(false)]
    [DataRow(true)]
    public async Task SnipMcp_WorkerWhoseCollectorBreaks_EndsAtTheBreakpointWithNoAnswer(bool hasTheServersYoungestGeneration)
    {
        ProcessStartInfo start = new("dotnet", [Path.Combine(AppContext.BaseDirectory, "Snip.Mcp.dll"), "answer-one-tool-call"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment[BreakOnOutOfMemory] = "1";
        start.Environment[MachExceptionMode] = "2";
        if (hasTheServersYoungestGeneration)
        {
            // As CallWorkerProcess sets them: half of the smallest share, in hexadecimal.
            start.Environment["DOTNET_GCgen0size"] = "1000000";
            start.Environment["DOTNET_GCgen0MaxBudget"] = "1000000";
        }

        using Process worker = Process.Start(start)!;
        byte[] request = Encoding.UTF8.GetBytes(string.Create(
            CultureInfo.InvariantCulture,
            $$$"""[{{{Environment.ProcessId}}},{{{80 * 1024 * 1024}}},"snip_json",{"arguments":["-n","[range(1000000000)]|length"]}]"""));
        byte[] length = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(length, request.Length);
        await worker.StandardInput.BaseStream.WriteAsync(length, TestContext.CancellationToken);
        await worker.StandardInput.BaseStream.WriteAsync(request, TestContext.CancellationToken);
        worker.StandardInput.Close();
        // Not cancelled with the test: what the worker wrote is read after it has been ended, too.
        Task<string> error = worker.StandardError.ReadToEndAsync(CancellationToken.None);
        string answer;
        try
        {
            answer = await worker.StandardOutput.ReadToEndAsync(TestContext.CancellationToken);
            await worker.WaitForExitAsync(TestContext.CancellationToken);
        }
        catch (OperationCanceledException)
        {
            // Described while it still runs, and then not left behind.
            string state = await WorkerState.DescribeAsync(worker);
            worker.Kill();
            Assert.Fail($"The worker did not end. {state}\nIts standard error:\n{await error}");
            return;
        }

        int expected = OperatingSystem.IsWindows() ? CallWorkerProgram.OutOfMemoryBreakpointStatus : CallWorkerProgram.OutOfMemorySignalExitCode;
        Assert.AreEqual(expected, worker.ExitCode, await error);
        Assert.AreEqual(string.Empty, answer);
    }

    // The environment of a process the server started, or nothing when none has started yet.
    private async Task<string[]> ReadChildEnvironmentAsync(int serverId)
    {
        foreach (string folder in Directory.EnumerateDirectories("/proc"))
        {
            try
            {
                // After the name in brackets: the state, then the parent's id.
                string status = await File.ReadAllTextAsync($"{folder}/stat", TestContext.CancellationToken);
                if (status[(status.LastIndexOf(')') + 1)..].Split(' ', StringSplitOptions.RemoveEmptyEntries)[1] == serverId.ToString(CultureInfo.InvariantCulture))
                {
                    return (await File.ReadAllTextAsync($"{folder}/environ", TestContext.CancellationToken)).Split('\0', StringSplitOptions.RemoveEmptyEntries);
                }
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                // It has ended, or is another user's.
            }
        }

        return [];
    }
}
