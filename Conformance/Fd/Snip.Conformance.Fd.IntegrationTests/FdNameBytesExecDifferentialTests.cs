using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Fd;

/// <summary>
/// Runs <c>snip find</c> and the pinned fd 10.5.2 with <c>-x</c> and <c>-X</c> over names that are not UTF-8, each beside one that holds a
/// real U+FFFD, each on a tree of its own, and compares exit code, the sorted lines of standard output and standard error and what is left
/// of the tree, byte for byte (ADR-0469). A program writes the names it was given in hexadecimal, so that its arguments are compared and
/// not how its output is passed on. Linux only: APFS refuses such names.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class FdNameBytesExecDifferentialTests
{
    // $d is a folder that is not UTF-8 and $u its neighbour, which .NET would read it as.
    private const string Names = "d=$(printf 'e/bad\\377'); u=$(printf 'e/bad\\357\\277\\275'); ";

    private const string MakeTree = Names +
        """
        set -e; mkdir n; cd n; mkdir -p "$d" "$u" alone
        printf '12345\n' > "$d/f"; printf '123456789\n' > "$u/f"
        printf 'one\n' > "$(printf 'bad\377')"; printf 'two\n' > "$(printf 'bad\357\277\275')"
        printf 'three\n' > "$(printf 'alone/o\377')"
        printf 'odd\n' > "$(printf 'alone/a\\n b%%\342\202')"
        printf '#!/bin/sh\nprintf "%%s|" "${0##*/n/}" "$@" | od -An -tx1\n' > "$(printf 'alone/run\377')"; chmod +x "$(printf 'alone/run\377')"
        """;

    // The arguments are read by sh, because .NET cannot hand a byte that is not UTF-8 to a child process.
    private const string RunInTree = Names + "cd n; cd {0}; exec \"$0\" \"$@\" {1}";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(".", "-t f . \"$d\" -x rm")]
    [DataRow(".", "-t f . \"$d\" -X rm")]
    [DataRow("\"$d\"", "-t f -a . -x rm")]
    [DataRow("\"$d\"", "-t f -a . -X rm")]
    [DataRow("\"$d\"", "-t f . -x rm")]
    [DataRow(".", "-t f -S -6b . \"$d\" -x rm")]
    [DataRow(".", "-t f -S -6b . e -x rm")]
    [DataRow(".", "-t f -x cat")]
    [DataRow(".", "-t f -X cat")]
    [DataRow(".", "-t f . alone -x cat")]
    [DataRow(".", "-t f . alone -X cat")]
    [DataRow(".", "-t f -x sh -c 'printf \"%s|\" \"$@\" | od -An -tx1' sh {} {/} {//} {.} 'é\\n{/.}'")]
    [DataRow(".", "-t f . alone -X sh -c 'printf \"[%s]\\n\" \"$@\" | LC_ALL=C sort | od -An -tx1' sh -- --in={}")]
    [DataRow(".", "-t x . alone -x {}")]
    [DataRow(".", "-t x . alone -a -x {} a")]
    [DataRow("alone", "-t x -x ./{/}")]
    [DataRow("\"$d\"", "-t f -x ../../alone/nothing")]
    [DataRow(".", "-t f . \"$d\" -x {}")]
    [DataRow(".", "-t f . \"$d\" -x no-such-program")]
    public async Task Find_RunsCommandsOnNamesOfAnyBytes_MatchesFd(string workingDirectory, string arguments)
    {
        string? fd = UpstreamEnvironment.Find("fd", Environment.GetEnvironmentVariable);
        if (fd is null)
        {
            Assert.Inconclusive($"fd is not installed: set {UpstreamEnvironment.VariableName("fd")} with Set-DifferentialEnvironment.ps1.");
        }

        string script = RunInTree.Replace("{0}", workingDirectory, StringComparison.Ordinal).Replace("{1}", arguments, StringComparison.Ordinal);

        Assert.AreEqual(await RunInNewTreeAsync(["-c", script, fd]), await RunInNewTreeAsync(["-c", script, SnipExecutablePath, "find"]));
    }

    [TestMethod]
    [DataRow(".", ". \"$d\"")]
    [DataRow("\"$d\"", "-a .")]
    public async Task Find_RemovingInAFolderThatIsNotUtf8_LeavesEveryFileOutsideIt(string workingDirectory, string search)
    {
        string script = RunInTree.Replace("{0}", workingDirectory, StringComparison.Ordinal).Replace("{1}", $"-t f {search} -x rm", StringComparison.Ordinal);
        string directory = Directory.CreateTempSubdirectory("snip-conformance-fd-exec-").FullName;
        try
        {
            await RunShellAsync(MakeTree, directory);
            string before = await ListTreeAsync(directory);

            await RunAsync(["-c", script, SnipExecutablePath, "find"], directory);

            Assert.AreEqual(before.Replace("./e/bad\u00ff/f\n", string.Empty, StringComparison.Ordinal), await ListTreeAsync(directory));
        }
        finally
        {
            await DeleteAsync(directory);
        }
    }

    private async Task<string> RunInNewTreeAsync(string[] arguments)
    {
        string directory = Directory.CreateTempSubdirectory("snip-conformance-fd-exec-").FullName;
        try
        {
            await RunShellAsync(MakeTree, directory);
            string run = await RunAsync(arguments, directory);
            string left = await ListTreeAsync(directory);

            // Each tree has a path of its own, which -a writes.
            return (run + left).Replace(directory, "<tree>", StringComparison.Ordinal);
        }
        finally
        {
            await DeleteAsync(directory);
        }
    }

    private async Task<string> ListTreeAsync(string directory) => await RunAsync(["-c", "cd n; LC_ALL=C find . | LC_ALL=C sort"], directory);

    // .NET cannot delete a name that is not UTF-8.
    private async Task DeleteAsync(string directory)
    {
        await RunShellAsync("rm -rf n", directory);
        Directory.Delete(directory, recursive: true);
    }

    // Latin-1 gives each byte a character of its own.
    private async Task<string> RunAsync(string[] arguments, string directory)
    {
        ProcessCommand command = new("/bin/sh", arguments, directory);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        IEnumerable<string> lines = Encoding.Latin1.GetString(result.StandardOutput.Span).Split('\n').Order(StringComparer.Ordinal);
        IEnumerable<string> errors = Encoding.Latin1.GetString(result.StandardError.Span).Split('\n').Order(StringComparer.Ordinal);
        return $"{result.ExitCode}\n{string.Join('\n', lines)}\n{string.Join('\n', errors)}\n";
    }

    private async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
    }
}
