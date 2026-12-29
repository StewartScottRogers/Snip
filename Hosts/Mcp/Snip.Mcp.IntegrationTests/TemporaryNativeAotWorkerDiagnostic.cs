using System.Buffers.Binary;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Mcp;

/// <summary>Temporary, for BL-1016, and not for merging: does a native AOT worker end at the breakpoint on macOS?</summary>
[TestClass]
public sealed class TemporaryNativeAotWorkerDiagnostic
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [Timeout(900_000, CooperativeCancellation = true)]
    public async Task NativeAotWorker_WhoseCollectorBreaks_Ends()
    {
        if (!OperatingSystem.IsMacOS())
        {
            Assert.Inconclusive("macOS only.");
        }

        DirectoryInfo? root = new(AppContext.BaseDirectory);
        while (root is not null && !File.Exists(Path.Combine(root.FullName, "Snip.slnx")))
        {
            root = root.Parent;
        }

        string published = Directory.CreateTempSubdirectory("snip-aot-").FullName;
        ProcessStartInfo publish = new("dotnet", ["publish", Path.Combine(root!.FullName, "Hosts", "Mcp", "Snip.Mcp"), "-c", "Release", "-r", RuntimeInformation.RuntimeIdentifier, "-o", published])
        {
            RedirectStandardOutput = true,
        };
        using (Process build = Process.Start(publish)!)
        {
            string log = await build.StandardOutput.ReadToEndAsync(TestContext.CancellationToken);
            await build.WaitForExitAsync(TestContext.CancellationToken);
            Assert.AreEqual(0, build.ExitCode, log);
        }

        List<string> results = [];
        foreach (bool hasTheLimitFromItsStart in new[] { false, true })
        {
            results.Add($"limit set at start: {hasTheLimitFromItsStart}: {await RunWorkerAsync(Path.Combine(published, "Snip.Mcp"), hasTheLimitFromItsStart)}");
            if (!File.Exists(Path.Combine(published, "Snip.Mcp")))
            {
                results.Add(string.Join(' ', Directory.EnumerateFiles(published)));
            }
        }

        // Failed on purpose, so that the job's log shows the results.
        Assert.Fail(string.Join('\n', results));
    }

    private async Task<string> RunWorkerAsync(string program, bool hasTheLimitFromItsStart)
    {
        ProcessStartInfo start = new(program, ["answer-one-tool-call"])
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        start.Environment["DOTNET_GCBreakOnOOM"] = "1";
        start.Environment["DOTNET_GCgen0size"] = "1000000";
        start.Environment["DOTNET_GCgen0MaxBudget"] = "1000000";
        if (hasTheLimitFromItsStart)
        {
            start.Environment["DOTNET_GCHeapHardLimit"] = "5000000";
        }

        Stopwatch watch = Stopwatch.StartNew();
        using Process worker = Process.Start(start)!;
        byte[] request = Encoding.UTF8.GetBytes(string.Create(
            CultureInfo.InvariantCulture,
            $$$"""[{{{Environment.ProcessId}}},{{{80 * 1024 * 1024}}},"snip_json",{"arguments":["-n","[range(1000000000)]|length"]}]"""));
        byte[] length = new byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(length, request.Length);
        await worker.StandardInput.BaseStream.WriteAsync(length, TestContext.CancellationToken);
        await worker.StandardInput.BaseStream.WriteAsync(request, TestContext.CancellationToken);
        worker.StandardInput.Close();
        Task<string> error = worker.StandardError.ReadToEndAsync(CancellationToken.None);
        Task<string> answer = worker.StandardOutput.ReadToEndAsync(CancellationToken.None);
        using CancellationTokenSource limit = new(TimeSpan.FromSeconds(120));
        try
        {
            await worker.WaitForExitAsync(limit.Token);
        }
        catch (OperationCanceledException)
        {
            string state = await WorkerState.DescribeAsync(worker);
            worker.Kill();
            return $"did not end. {state}\n{await error}";
        }

        return $"ended with code {worker.ExitCode} after {watch.Elapsed.TotalSeconds:F1} s, answer of {(await answer).Length} characters.\n{await error}";
    }
}
