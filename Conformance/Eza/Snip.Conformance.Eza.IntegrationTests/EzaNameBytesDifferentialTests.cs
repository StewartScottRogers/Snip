using System.Diagnostics;
using System.Text;

namespace Snip.Conformance.Eza;

/// <summary>
/// Runs <c>snip list</c> and the pinned eza 0.23.5 over names that are not UTF-8, given as arguments and below them, on Linux, and
/// compares exit code, standard output and standard error byte for byte (ADR-0423). A shell gives both programs their arguments, because .NET cannot
/// hand such a byte to a child process. Beside each such name stands one with U+FFFD, which is what .NET reads for it.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class EzaNameBytesDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    private const string MakeTree =
        """
        set -e; umask 022; mkdir t; cd t
        printf 1 > "$(printf 'b\377.txt')"; printf 22 > "$(printf 'b\357\277\275.txt')"; printf 333 > "$(printf 'cut\342\202x')"
        mkdir "$(printf 'd\377')" "$(printf 'd\357\277\275')" "$(printf 'd\377/s\376')"
        printf 4444 > "$(printf 'd\377/in')"; printf 55555 > "$(printf 'd\377/n\377')"; printf 666666 > "$(printf 'd\377/s\376/deep')"
        printf 7777777 > "$(printf 'd\357\277\275/beside')"; printf 'int a;\n' > "$(printf 'd\377/a.c')"; printf 'int b;\nint c;\n' > "$(printf 'd\357\277\275/b.c')"
        ln -s "$(printf 'b\377.txt')" "$(printf 'l\377')"; ln -s "$(printf 'd\377')" ld; ln -s "$(printf 'gone\377')" broken
        printf 1 > "$(printf -- '-l\377')"; printf 1 > "$(printf 'new\nline\377')"
        """;

    // The arguments as sh reads them, after these names.
    private const string Names =
        """b=$(printf 'b\377.txt'); r=$(printf 'b\357\277\275.txt'); c=$(printf 'cut\342\202x'); d=$(printf 'd\377'); rd=$(printf 'd\357\277\275'); l=$(printf 'l\377'); s=$(printf 's\376'); """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-1 \"$b\"")]
    [DataRow("-1 \"$d\"")]
    [DataRow("-l \"$b\"")]
    [DataRow("-l \"$b\" \"$r\" \"$c\"")]
    [DataRow("-l \"$d\"")]
    [DataRow("-T \"$b\"")]
    [DataRow("-T \"$d\"")]
    [DataRow("-lT \"$d\" \"$b\"")]
    [DataRow("-1 \"$d\" \"$rd\"")]
    [DataRow("-1 \"$d/\"")]
    [DataRow("-1 \"$d/$s\" \"$d/in\"")]
    [DataRow("-1R \"$d\"")]
    [DataRow("-1d \"$d\" \"$rd\"")]
    [DataRow("-1d --icons=always \"$d\"")]
    [DataRow("-l \"$l\" ld broken")]
    [DataRow("-1X \"$l\" ld")]
    [DataRow("-TX ld")]
    [DataRow("-l --total-size \"$d\" \"$rd\"")]
    [DataRow("-l --loc=lines \"$d\"")]
    [DataRow("--code \"$d\"")]
    [DataRow("-l -@ \"$b\"")]
    [DataRow("-1 --absolute=on ld \"$d\" \"$b\"")]
    [DataRow("-1 --absolute=follow \"$b\" \"$l\" \"$d/in\"")]
    [DataRow("-1 --hyperlink=always \"$c\" \"$d\"")]
    [DataRow("-1F --classify=always \"$l\" \"$d\"")]
    [DataRow("-1 --color=always \"$d\" \"$b\"")]
    public async Task Arguments_ThatAreNotUtf8_MatchEza(string arguments) => await AssertMatchesEzaAsync(".", arguments);

    [TestMethod]
    [DataRow("-1 \"$(printf 'none\\377')\"")]
    [DataRow("-1 \"$(printf 'no\\342\\202x\\nq\"')\" \"$b\"")]
    [DataRow("-1 '' \"$b\" ''")]
    [DataRow("-1 \"$(printf 'new\\nline\\377')\"")]
    [DataRow("-1 \"$(printf '\\377-l')\"")]
    [DataRow("-1 -- \"$(printf -- '-l\\377')\"")]
    [DataRow("-1 \"$(printf 'sur\\355\\262\\200')\" \"$(printf 'big\\364\\220\\200\\200')\" \"$b\"")]
    public async Task ArgumentsThatCouldBeTakenForOthers_AreReadOneByOne_MatchEza(string arguments) => await AssertMatchesEzaAsync(".", arguments);

    [TestMethod]
    [DataRow("-l .")]
    [DataRow("-1R .")]
    [DataRow("-T .")]
    [DataRow("-l --total-size .")]
    [DataRow("-1 -I 'b?.txt' .")]
    public async Task NamesBelowADirectory_ThatAreNotUtf8_MatchEza(string arguments) => await AssertMatchesEzaAsync(".", arguments);

    [TestMethod]
    [DataRow("-l .")]
    [DataRow("-l --total-size \"$s\"")]
    [DataRow("-1 --absolute=on in")]
    [DataRow("-TX .")]
    public async Task WorkingDirectory_ThatIsNotUtf8_MatchesEza(string arguments) => await AssertMatchesEzaAsync("\"$d\"", arguments);

    [TestMethod]
    public async Task ArgumentsOfSnipStartedByDotnet_AreReadByTheirBytes()
    {
        string directory = await MakeTreeAsync();
        try
        {
            const string Arguments = "-1 '' \"$b\" \"$r\" \"$d\" ''";
            string started = await RunAsync($"dotnet '{Path.ChangeExtension(SnipExecutablePath, ".dll")}' list", ".", Arguments, directory);

            Assert.AreEqual(await RunAsync($"'{SnipExecutablePath}' list", ".", Arguments, directory), started);
            StringAssert.Contains(started, "\nin\n", StringComparison.Ordinal);
        }
        finally
        {
            await DeleteTreeAsync(directory);
        }
    }

    private async Task AssertMatchesEzaAsync(string workingDirectory, string arguments)
    {
        string? eza = UpstreamEnvironment.Find("eza", Environment.GetEnvironmentVariable);
        if (eza is null)
        {
            Assert.Inconclusive($"eza is not installed: set {UpstreamEnvironment.VariableName("eza")} with Set-DifferentialEnvironment.ps1.");
        }

        string directory = await MakeTreeAsync();
        try
        {
            Assert.AreEqual(await RunAsync($"'{eza}'", workingDirectory, arguments, directory), await RunAsync($"'{SnipExecutablePath}' list", workingDirectory, arguments, directory));
        }
        finally
        {
            await DeleteTreeAsync(directory);
        }
    }

    private async Task<string> MakeTreeAsync()
    {
        string directory = Directory.CreateTempSubdirectory("snip-conformance-eza-names-").FullName;
        await RunShellAsync(MakeTree, directory);
        return directory;
    }

    // .NET cannot delete a name that is not UTF-8.
    private async Task DeleteTreeAsync(string directory)
    {
        await RunShellAsync("rm -rf t", directory);
        Directory.Delete(directory, recursive: true);
    }

    // Every byte is one character, so that no two outputs are taken for the same.
    private async Task<string> RunAsync(string program, string workingDirectory, string arguments, string directory)
    {
        string script = $"unset LS_COLORS EZA_COLORS EXA_COLORS NO_COLOR COLUMNS; {Names}cd t; cd {workingDirectory}; exec {program} {arguments}";
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand("/bin/sh", ["-c", script], directory), TestContext.CancellationToken);
        return $"{result.ExitCode}\n{Encoding.Latin1.GetString(result.StandardOutput.Span)}\n{Encoding.Latin1.GetString(result.StandardError.Span)}";
    }

    private async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
    }
}
