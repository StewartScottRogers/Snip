using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 over names of any bytes, most beside one that holds a real U+FFFD, and compares exit code,
/// the sorted lines of standard output and standard error byte for byte (ADR-0454). Linux only: APFS refuses such names.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class FdNameBytesDifferentialTests
{
    private const string MakeTree =
        """
        set -e; mkdir n; cd n
        printf 1111 > "$(printf 'bad\377')"; printf 22222222 > "$(printf 'bad\357\277\275')"; chmod +x "$(printf 'bad\357\277\275')"
        printf 1 > "$(printf 'c1\23331m')"; printf 1 > "$(printf 'cut\342\202')"; printf 1 > "$(printf 'p\377.rs')"
        printf 1 > "$(printf 'ex\377')"; chmod +x "$(printf 'ex\377')"
        ln -s "$(printf 'bad\377')" "$(printf 'l\377')"; ln -s nowhere "$(printf 'o\377')"
        mkdir "$(printf 'd\377')" "$(printf 'd\357\277\275')" "$(printf 'e\377')"
        : > "$(printf 'd\377/in\376')"; : > "$(printf 'd\377/skip')"; echo skip > "$(printf 'd\377/.ignore')"
        : > "$(printf 'd\357\277\275/other')"; echo 'in*' > "$(printf 'd\357\277\275/.ignore')"
        """;

    // The arguments are read by sh, because .NET cannot hand a byte that is not UTF-8 to a child process. $d is a folder that is not UTF-8.
    private const string RunInTree = "d=$(printf 'd\\377'); cd n; cd {0}; exec \"$0\" \"$@\" {1}";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(".", "")]
    [DataRow(".", "-0")]
    [DataRow(".", "-a")]
    [DataRow(".", "-H --no-ignore")]
    [DataRow(".", "-t x")]
    [DataRow(".", "-t l")]
    [DataRow(".", "-t e")]
    [DataRow(".", "-t d")]
    [DataRow(".", "-S -5b")]
    [DataRow(".", "-S +6b")]
    [DataRow(".", "--changed-within 1d bad")]
    [DataRow(".", "--changed-before 1d")]
    [DataRow(".", "-L")]
    [DataRow(".", "-L -t f -S -5b")]
    [DataRow(".", "-L -t l")]
    [DataRow(".", "--color always")]
    [DataRow(".", "-L --color always")]
    [DataRow(".", "--format '{}|{/}|{//}|{.}|{/.}'")]
    [DataRow(".", "--format '{}' --path-separator +")]
    [DataRow(".", "--path-separator +")]
    [DataRow(".", "'^bad'")]
    [DataRow(".", "\"$(printf 'bad\\377')\"")]
    [DataRow(".", "-e \"$(printf 'bad\\377')\" . \"$d\"")]
    [DataRow(".", "-g '*.rs'")]
    [DataRow(".", ". \"$d\"")]
    [DataRow(".", ". \"$d/\" -a")]
    [DataRow(".", ". \"$PWD/$d\"")]
    [DataRow(".", ". \"$(printf 'none\\342\\202')\"")]
    [DataRow("\"$d\"", "")]
    [DataRow("\"$d\"", "-a -H")]
    [DataRow("\"$d\"", ". ..")]
    public async Task Find_NamesOfAnyBytes_MatchesFd(string workingDirectory, string arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        string directory = Directory.CreateTempSubdirectory("snip-conformance-fd-names-").FullName;
        try
        {
            await RunShellAsync(MakeTree, directory);
            string script = RunInTree.Replace("{0}", workingDirectory, StringComparison.Ordinal).Replace("{1}", arguments, StringComparison.Ordinal);

            Assert.AreEqual(await RunAsync(["-c", script, fd], directory), await RunAsync(["-c", script, SnipExecutablePath, "find"], directory));
        }
        finally
        {
            // .NET cannot delete a name that is not UTF-8.
            await RunShellAsync("rm -rf n", directory);
            Directory.Delete(directory, recursive: true);
        }
    }

    // Latin-1 gives each byte a character of its own.
    private async Task<string> RunAsync(string[] arguments, string directory)
    {
        ProcessCommand command = new("/bin/sh", arguments, directory) { Environment = new Dictionary<string, string?> { ["LS_COLORS"] = "*.rs=31:ln=36:fi=32:ex=33:di=34:or=35", ["NO_COLOR"] = null } };
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        IEnumerable<string> lines = Encoding.Latin1.GetString(result.StandardOutput.Span).Split('\n', '\0').Order(StringComparer.Ordinal);
        return $"{result.ExitCode}\n{string.Join('\n', lines)}\n{Encoding.Latin1.GetString(result.StandardError.Span)}";
    }

    private async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
    }
}
