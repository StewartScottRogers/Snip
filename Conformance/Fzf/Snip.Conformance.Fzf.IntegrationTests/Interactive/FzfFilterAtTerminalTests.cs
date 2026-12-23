using System.Text;
using Snip.Conformance.PseudoTerminal;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// Runs the pinned fzf 0.76.0 and <c>snip fuzzy</c> with <c>-f</c> and a terminal as standard input, and compares the exit code
/// and standard output byte for byte. Linux only (<see cref="PtyDriver"/>).
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class FzfFilterAtTerminalTests
{
    public required TestContext TestContext { get; set; }

    [TestMethod]
    [DataRow(null, "x-file\nd/x-below\n", "-f", "x")]
    [DataRow("", "x-file\nd/x-below\n", "-f", "x")]
    [DataRow(null, "", "-f", "zzz")]
    [DataRow(null, "two\nlines\n", "-f", "lines", "--read0")]
    [DataRow("printf 'x1\\ny\\nx2'; exit 3", "x1\nx2\n", "-f", "x")]
    [DataRow("echo x {q}", "x {q}\n", "-f", "x")]
    [DataRow("echo x1", "x2\n", "-f", "x", "--bind", "start:reload:echo x2")]
    public async Task Filter_StandardInputIsATerminal_ReadsTheSameCandidatesAsFzf(string? defaultCommand, string expected, params string[] arguments)
    {
        string fzf = FzfFinderComparer.RequireFzf();
        DirectoryInfo folder = Directory.CreateTempSubdirectory("snip-conformance-filter-");
        try
        {
            folder.CreateSubdirectory("d");
            foreach (string file in new[] { "x-file", "d/x-below", "two\nlines" })
            {
                await File.WriteAllTextAsync(Path.Combine(folder.FullName, file), string.Empty, TestContext.CancellationToken);
            }

            PtyResult upstream = await RunAsync(fzf, arguments, folder, defaultCommand);
            PtyResult snip = await RunAsync(FzfFinderComparer.SnipExecutablePath, ["fuzzy", .. arguments], folder, defaultCommand);

            Assert.AreEqual(expected, Encoding.UTF8.GetString(upstream.StandardOutput.Span));
            Assert.AreEqual(expected, Encoding.UTF8.GetString(snip.StandardOutput.Span));
            Assert.AreEqual(upstream.ExitCode, snip.ExitCode);
            Assert.AreEqual(expected.Length > 0 ? 0 : 1, snip.ExitCode);
        }
        finally
        {
            folder.Delete(recursive: true);
        }
    }

    private Task<PtyResult> RunAsync(string program, string[] arguments, DirectoryInfo folder, string? defaultCommand) =>
        new PtyDriver(FzfFinderCase.StandardSize) { StandardInputIsTerminal = true }.RunAsync(
            new ProcessCommand(program, arguments, folder.FullName) { Environment = new Dictionary<string, string?> { ["FZF_DEFAULT_COMMAND"] = defaultCommand } },
            new PtyScript(),
            TestContext.CancellationToken);
}
