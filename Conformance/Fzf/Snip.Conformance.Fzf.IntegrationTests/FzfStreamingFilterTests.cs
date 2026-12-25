using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Fzf;

/// <summary>
/// Runs <c>snip fuzzy</c> and the pinned fzf 0.76.0 with <c>-f</c> and <c>--no-sort</c> while their input is still open, and checks that
/// each match comes through the output pipe before the next line is written, and that the program ends once its output has no reader.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfStreamingFilterTests
{
    private static readonly TimeSpan TimeLimit = TimeSpan.FromMinutes(2);

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public required TestContext TestContext { get; set; }

    [TestMethod]
    [TestCategory("Integration")]
    [DataRow("fzf")]
    [DataRow("snip")]
    public async Task Filter_WithoutSorting_PrintsEachMatchWhileStandardInputIsOpen(string program)
    {
        using Process process = Start(program, "-f", "x", "--no-sort");
        try
        {
            await process.StandardInput.WriteAsync("x1\ny\nx2");
            await process.StandardInput.FlushAsync(TestContext.CancellationToken);
            Assert.AreEqual("x1", await ReadLineAsync(process));

            await process.StandardInput.WriteAsync("b\nx3");
            await process.StandardInput.FlushAsync(TestContext.CancellationToken);
            Assert.AreEqual("x2b", await ReadLineAsync(process));
            Assert.IsFalse(process.HasExited);

            process.StandardInput.Close();
            Assert.AreEqual("x3", await ReadLineAsync(process));
            Assert.IsNull(await ReadLineAsync(process));
            await process.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(TimeLimit, TestContext.CancellationToken);
            Assert.AreEqual(0, process.ExitCode);
        }
        finally
        {
            process.Kill(entireProcessTree: true);
        }
    }

    [TestMethod]
    [TestCategory("Integration")]
    public async Task Filter_TheReaderOfTheOutputGoes_EndsAlthoughTheReloadNeverDoes()
    {
        string command = OperatingSystem.IsWindows() ? "for /l %i in (1,0,2) do @echo x1" : "while :; do echo x1; done";
        using Process process = Start("snip", "-f", "x", "--no-sort", $"--bind=start:reload:{command}");
        try
        {
            Assert.AreEqual("x1", await ReadLineAsync(process));

            process.StandardOutput.Close();

            await process.WaitForExitAsync(TestContext.CancellationToken).WaitAsync(TimeLimit, TestContext.CancellationToken);
            Assert.AreEqual(0, process.ExitCode);
        }
        finally
        {
            process.Kill(entireProcessTree: true);
        }
    }

    private static Process Start(string program, params string[] arguments)
    {
        string? path = program == "snip" ? SnipExecutablePath : UpstreamEnvironment.Find("fzf", System.Environment.GetEnvironmentVariable);
        if (path is null)
        {
            Assert.Inconclusive($"fzf is not installed: set {UpstreamEnvironment.VariableName("fzf")} with Set-DifferentialEnvironment.ps1.");
        }

        ProcessStartInfo start = new(path, program == "snip" ? ["fuzzy", .. arguments] : arguments)
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false),
        };
        foreach (string variable in new[] { "FZF_DEFAULT_OPTS", "FZF_DEFAULT_OPTS_FILE", "FZF_DEFAULT_COMMAND", "SHELL" })
        {
            start.Environment.Remove(variable);
        }

        return Process.Start(start)!;
    }

    private async Task<string?> ReadLineAsync(Process process) =>
        await process.StandardOutput.ReadLineAsync(TestContext.CancellationToken).AsTask().WaitAsync(TimeLimit, TestContext.CancellationToken);
}
