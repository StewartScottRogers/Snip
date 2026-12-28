using System.Text;

namespace Snip.Conformance.Ripgrep;

/// <summary>
/// Runs <c>snip search</c> and the pinned rg 16.0.0 over names that are not UTF-8, each beside one that holds a real U+FFFD, and compares
/// exit code, standard output and standard error byte for byte, the lines in byte order unless the command line sorts them (ADR-0473).
/// Linux only: APFS refuses such names.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class RipgrepNameBytesDifferentialTests
{
    // $F holds the byte FF, which is not UTF-8, and $U the U+FFFD that .NET would read it as.
    // The --pre program run$F puts 64 KiB of empty lines, which "." does not match, between its "ran" line and the file. A .gz file's
    // NUL byte is then never in the first buffer of 64 KiB, so "ran" and the binary file warning are printed however the pipe delivers it.
    private const string Names = "F=$(printf 'bad\\377'); U=$(printf 'bad\\357\\277\\275'); ";

    private const string MakeTree = Names +
        """
        set -e
        mkdir d "w$F" "w$U" "d/e$F" "d/e$U" .git
        echo 1111 > "d/$F"; echo 22222222 > "d/$U"
        echo 1111 > "d/e$F/in"; echo 22222222 > "d/e$U/in"
        echo aaa > "w$F/one"; echo bbbbbbbb > "w$U/one"
        echo skipped > "w$F/.ignore"; echo one > "w$U/.ignore"; echo 1111 > "w$F/skipped"
        echo 1111 > "p$F"; echo 2222 > "p$U"
        echo "*.gz" > "i$F"; echo nothing > "i$U"
        printf 'd/bad\377\n' > list; printf 'd/bad\377\0' > list0
        printf -- '--ignore-file\ni\377\n' > config; mv "i$F" "$(printf 'i\377')"; cp "$(printf 'i\377')" "i$F"; cp "i$U" "$(printf 'i\357\277\275')"
        printf '#!/bin/sh\necho ran\nhead -c 65536 /dev/zero | tr "\\0" "\\n"\ncat "$1"\n' > "run$F"; chmod +x "run$F"
        printf '#!/bin/sh\necho other\n' > "run$U"; chmod +x "run$U"
        ln -s "../d/$F" "w$F/link"
        gzip -c "d/$F" > "d/$F.gz"; gzip -c "d/$U" > "d/$U.gz"
        touch -d 2020-01-04 "d/$F"; touch -d 2020-01-03 "d/$U"; touch -d 2020-01-02 "d/e$F/in"; touch -d 2020-01-01 "d/e$U/in"
        touch -d 2021-01-01 "d/$F.gz"; touch -d 2021-01-02 "d/$U.gz"
        """;

    // The arguments are read by sh, because .NET cannot hand a byte that is not UTF-8 to a child process.
    private const string RunInTree = Names + "cd {0}; {2}exec \"$0\" \"$@\" {1}";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(".", "-l 1111 d")]
    [DataRow(".", ". d")]
    [DataRow(".", "--files-without-match 1111 d")]
    [DataRow(".", "--sort path . d")]
    [DataRow(".", "--sortr path . d")]
    [DataRow(".", "--sort modified -l . d")]
    [DataRow(".", "--sortr accessed -l . d")]
    [DataRow(".", "--sort path --json 1111 d")]
    [DataRow(".", "--files d")]
    [DataRow(".", "-c . d")]
    [DataRow(".", "-j1 --heading -n . d")]
    [DataRow(".", "--max-filesize 6 . d")]
    [DataRow(".", ". \"d/$F\"")]
    [DataRow(".", ". \"d/e$F\"")]
    [DataRow(".", "-H . \"d/$F\" \"d/$U\" --sort path")]
    [DataRow(".", "1 \"d/no$F\"")]
    [DataRow(".", "-f \"p$F\" d")]
    [DataRow(".", "--ignore-file \"i$F\" --files d")]
    [DataRow(".", ". --in list")]
    [DataRow(".", "-H . --in0 list0")]
    [DataRow(".", "--color always --hyperlink-format 'file://{path}' 1111 d")]
    [DataRow(".", "--pre cat --sort path . d")]
    [DataRow(".", "--pre cat . \"d/$F\"")]
    [DataRow(".", "--pre false . \"d/$F\"")]
    [DataRow(".", "--pre \"./run$F\" --sort path . d")]
    [DataRow(".", "-z --sort path 1111 d")]
    [DataRow("\"w$F\"", "--sort path .")]
    [DataRow("\"w$F\"", "--files --sort path")]
    [DataRow("\"w$F\"", ". one")]
    [DataRow("\"w$F\"", "--pre cat . one")]
    [DataRow("\"w$F\"", "-L --sort path 1111")]
    [DataRow("\"w$F\"", "--color always --hyperlink-format 'file://{path}' aaa one")]
    [DataRow(".", "--sort path . \"w$F\"")]
    [DataRow(".", "\"$F\" d")]
    [DataRow(".", "-e \"$F\" d")]
    [DataRow(".", "-g \"$F\" 1 d")]
    [DataRow(".", "--glob=\"$F\" 1 d")]
    [DataRow(".", "-g\"$F\" 1 d")]
    [DataRow(".", "--iglob \"$F\" 1 d")]
    [DataRow(".", "-r \"$F\" 1 d")]
    [DataRow(".", "--type-add \"x:$F\" -tx 1 d")]
    public async Task Search_NamesOfAnyBytes_MatchesRg(string workingDirectory, string arguments) => await AssertMatchesRgAsync(workingDirectory, arguments, string.Empty);

    [TestMethod]
    [DataRow("printf 'd/bad\\377\\0' | ", "-H . --in0 -")]
    [DataRow("export RIPGREP_CONFIG_PATH=config; ", "--files d")]
    public async Task Search_NamesReadFromElsewhere_MatchesRg(string setUp, string arguments) => await AssertMatchesRgAsync(".", arguments, setUp);

    private async Task AssertMatchesRgAsync(string workingDirectory, string arguments, string setUp)
    {
        string? rg = UpstreamEnvironment.Find("ripgrep", Environment.GetEnvironmentVariable);
        if (rg is null)
        {
            Assert.Inconclusive($"The pinned rg is not installed: set {UpstreamEnvironment.VariableName("ripgrep")} with Set-DifferentialEnvironment.ps1.");
        }

        string script = RunInTree.Replace("{0}", workingDirectory, StringComparison.Ordinal)
            .Replace("{2}", setUp, StringComparison.Ordinal)
            .Replace("{1}", arguments, StringComparison.Ordinal);
        string directory = Directory.CreateTempSubdirectory("snip-conformance-ripgrep-bytes-").FullName;
        try
        {
            ProcessResult made = await RunAsync(new ProcessCommand("/bin/sh", ["-c", MakeTree.ReplaceLineEndings("\n")], directory));
            Assert.AreEqual(0, made.ExitCode, Encoding.UTF8.GetString(made.StandardError.Span));
            bool sorted = arguments.Contains("--sort", StringComparison.Ordinal);

            string expected = Describe(await RunAsync(new ProcessCommand("/bin/sh", ["-c", script, rg], directory)), sorted);
            string actual = Describe(await RunAsync(new ProcessCommand("/bin/sh", ["-c", script, SnipExecutablePath, "search"], directory)), sorted);

            Assert.AreEqual(expected, actual, $"rg {arguments}");
        }
        finally
        {
            await RunAsync(new ProcessCommand("/bin/sh", ["-c", "rm -rf -- \"$1\"", "sh", directory], Path.GetTempPath()));
        }
    }

    // Latin-1 maps every byte to one character, so names that are not UTF-8 stay apart. Without --sort the order of files is not fixed.
    private static string Describe(ProcessResult result, bool sorted)
    {
        string[] lines = Encoding.Latin1.GetString(result.StandardOutput.Span).Split('\n');
        if (!sorted)
        {
            Array.Sort(lines, StringComparer.Ordinal);
        }

        return $"exit {result.ExitCode}\n{string.Join('\n', lines)}\nstderr:\n{Encoding.Latin1.GetString(result.StandardError.Span)}";
    }

    private Task<ProcessResult> RunAsync(ProcessCommand command) =>
        new RipgrepRunner(new ChildProcessRunner(), hasStandardInput: false).RunAsync(command, TestContext.CancellationToken);
}
