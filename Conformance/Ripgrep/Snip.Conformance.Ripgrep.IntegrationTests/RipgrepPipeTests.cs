using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>Runs the snip executable, and the pinned rg 16.0.0, over pipes that are still open or that nobody reads any more (ADR-0317).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class RipgrepPipeTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    /// <summary>rg prints the line at once only with <c>--line-buffered</c>, or on a terminal.</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow("hello")]
    [DataRow("--line-buffered", "hello")]
    public async Task StandardInputStillOpen_PrintsTheMatchBeforeItEnds(params string[] arguments)
    {
        using Process snip = Start(SnipExecutablePath, ["search", .. arguments]);
        await snip.StandardInput.WriteAsync("a hello\n");
        await snip.StandardInput.FlushAsync(TestContext.CancellationToken);

        string? line = await snip.StandardOutput.ReadLineAsync(TestContext.CancellationToken);
        bool hadEnded = snip.HasExited;
        snip.StandardInput.Close();
        await snip.WaitForExitAsync(TestContext.CancellationToken);

        Assert.AreEqual("a hello", line);
        Assert.IsFalse(hadEnded);
        Assert.AreEqual(0, snip.ExitCode);
    }

    // Not beside other tests: macOS makes a pipe and marks it close-on-exec in two steps, so a program another test
    // starts in between keeps the read end, and then the reader has not gone.
    [TestMethod]
    [DoNotParallelize]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow(0, 1, "hello", DisplayName = "less than a block")]
    [DataRow(1, 5_000, "hello", DisplayName = "more than a block")]
    [DataRow(1, 1, "--line-buffered", "hello", DisplayName = "--line-buffered")]
    [DataRow(0, 1, "--block-buffered", "hello", DisplayName = "--block-buffered")]
    [DataRow(0, 5_000, "-c", "hello", DisplayName = "-c")]
    [DataRow(1, 5_000, "--json", "hello", DisplayName = "--json")]
    [DataRow(1, 1, "--passthru", "zzz", DisplayName = "nothing matches")]
    public async Task ReaderOfTheOutputHasGone_ExitsQuietly_MatchesRg(int exitCode, int lines, params string[] arguments)
    {
        string? rgPath = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rgPath is null)
        {
            Assert.Inconclusive($"The pinned rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")} with Set-DifferentialEnvironment.ps1.");
        }

        string input = string.Concat(Enumerable.Repeat("a hello\n", lines));
        (int ExitCode, string Error) rg = await RunWithoutReaderAsync(rgPath, arguments, input);
        (int ExitCode, string Error) snip = await RunWithoutReaderAsync(SnipExecutablePath, ["search", .. arguments], input);

        Assert.AreEqual((exitCode, string.Empty), rg);
        Assert.AreEqual(rg, snip);
    }

    // The program waits for its input, so its output's reader has gone before it writes anything.
    private async Task<(int ExitCode, string Error)> RunWithoutReaderAsync(string executable, string[] arguments, string input)
    {
        using Process program = Start(executable, arguments);
        program.StandardOutput.Close();
        Task<string> error = program.StandardError.ReadToEndAsync(TestContext.CancellationToken);
        try
        {
            await program.StandardInput.WriteAsync(input);
            program.StandardInput.Close();
        }
        catch (IOException)
        {
            // It ended before it had read everything.
        }

        await program.WaitForExitAsync(TestContext.CancellationToken);
        return (program.ExitCode, await error);
    }

    private static Process Start(string executable, string[] arguments)
    {
        ProcessStartInfo start = new(executable, arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };
        start.Environment.Remove("RIPGREP_CONFIG_PATH");
        return Process.Start(start)!;
    }
}
