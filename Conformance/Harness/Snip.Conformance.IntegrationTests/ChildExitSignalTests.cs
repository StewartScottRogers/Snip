using System.Globalization;
using System.Text;

namespace Snip.Conformance;

/// <summary>
/// Runs <c>snip</c> from a program that ignores <c>SIGCHLD</c>, which <c>snip</c> then starts with (ADR-0417). The upstreams are not
/// run beside it: fd and rg fail in that state.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class ChildExitSignalTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [Timeout(120_000, CooperativeCancellation = true)]
    [DataRow("./a.txt\n", "find", "a.txt", "-x", "echo")]
    [DataRow("./a.txt\n", "find", "a.txt", "-X", "echo")]
    [DataRow("hello\n", "search", "--pre", "cat", "hello", "a.txt")]
    [DataRow("hello\n", "view", "--paging=always", "--pager", "cat", "--style=plain", "a.txt")]
    [DataRow("hello\n", "data", "-n", "put", "end{print system(\"echo hello\")}")]
    [DataRow("hello\n", "data", "-n", "put", "end{print | \"cat\", \"hello\"}")]
    [DataRow("a=1\n", "data", "--prepipe", "echo a=1; cat >/dev/null", "cat", "a.txt")]
    public async Task Snip_StartedWithTheSignalIgnored_SeesItsProgramsEnd(string expectedOutput, params string[] arguments)
    {
        ProcessResult result = await RunWithTheSignalIgnoredAsync(arguments);

        Assert.AreEqual(string.Empty, Encoding.UTF8.GetString(result.StandardError.Span));
        Assert.AreEqual(expectedOutput, Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual(0, result.ExitCode);
    }

    /// <summary>mlr's programs get the default setting too, whatever mlr was started with.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [Timeout(120_000, CooperativeCancellation = true)]
    public async Task Snip_StartedWithTheSignalIgnored_StartsItsProgramsWithTheDefault()
    {
        const long ChildExitSignalBit = 1L << (17 - 1);

        ProcessResult result = await RunWithTheSignalIgnoredAsync("data", "-n", "put", "end{print exec(\"grep\", [\"SigIgn\", \"/proc/self/status\"])}");

        string ignored = Encoding.UTF8.GetString(result.StandardOutput.Span).Replace("SigIgn:", string.Empty, StringComparison.Ordinal).Trim();
        Assert.AreEqual(0, long.Parse(ignored, NumberStyles.HexNumber, CultureInfo.InvariantCulture) & ChildExitSignalBit, ignored);
    }

    // Bash, because dash does not ignore this signal when it is told to.
    private async Task<ProcessResult> RunWithTheSignalIgnoredAsync(params string[] arguments)
    {
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-child-exit-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(folder.FullName, "a.txt"), "hello\n", TestContext.CancellationToken);
            string snip = Path.Combine(AppContext.BaseDirectory, "snip");
            ProcessCommand command = new("/usr/bin/env", ["bash", "-c", "trap '' CHLD; exec \"$0\" \"$@\"", snip, .. arguments], folder.FullName);
            return await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }
}
