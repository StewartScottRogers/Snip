using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> and the pinned gdu 6.0.0 over odd names, on Linux of any bytes, and over directories that can be listed but
/// not searched, or not read at all, and compares exit code, standard output and standard error. A listing is compared with each
/// byte that is not UTF-8 read as U+FFFD, which is what snip writes for it (ADR-0297); an export has them so in both.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
public sealed partial class GduNameDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    private const string MakeNamesOfAnyBytes =
        """
        set -e; : > empty.yaml; mkdir n; cd n
        printf 1 > "$(printf 'x\377')"; printf 22 > "$(printf 'x\376')"; printf 333 > "$(printf 'x\357\277\275')"
        printf 4444 > "$(printf 'new\nline')"; printf 55555 > "$(printf 'esc\033[31m')"; printf 666666 > "$(printf 'cut\342\202')"
        printf 7777777 > "$(printf 'sur\355\262\200')"; printf 88888888 > "$(printf '%0255d' 0)"
        mkdir "$(printf 'd\377')" "$(printf 'd\357\277\275')"
        head -c 9000 /dev/zero > "$(printf 'd\377/inner')"; printf 1 > "$(printf 'd\357\277\275/other')"
        ln -s "$(printf 'x\376')" "$(printf 'l\377')"; ln -s . loop; ln -s self self; mkfifo pipe pipe.zip
        """;

    // An accented letter in both of its forms, in two different names: APFS takes the two forms of one name for the same file.
    private const string MakeNamesInUtf8 =
        """
        set -e; : > empty.yaml; mkdir u; cd u
        printf 1 > "$(printf 'composed\303\251')"; printf 22 > "$(printf 'decomposede\314\201')"; printf 333 > "$(printf 'x\357\277\275')"
        printf 4444 > "$(printf 'new\nline')"; printf 55555 > "$(printf 'esc\033[31m')"; printf 666666 > "$(printf 'wide\360\237\230\200')"
        printf 88888888 > "$(printf '%0255d' 0)"; mkdir "$(printf 'd\357\277\275')"; head -c 9000 /dev/zero > "$(printf 'd\357\277\275/inner')"
        ln -s "$(printf 'x\357\277\275')" "$(printf 'l\357\277\275')"; ln -s . loop; ln -s self self; mkfifo pipe pipe.zip
        """;

    private const string MakeClosedDirectories =
        """
        set -e; : > empty.yaml; mkdir -p p/listed/sub p/closed; printf 1 > p/listed/file; printf 1 > p/closed/x; printf 1 > p/ok
        chmod 444 p/listed; chmod 000 p/closed
        """;

    public TestContext TestContext { get; set; } = null!;

    /// <summary>Linux only: APFS refuses a name that is not UTF-8, so the tree cannot be made on macOS.</summary>
    /// <param name="commandLine">The options.</param>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("-np n")]
    [DataRow("-npa n")]
    [DataRow("-npL n")]
    [DataRow("-np --show-symlink-target n")]
    [DataRow("-np --sequential --depth 2 n")]
    [DataRow("-np -t 9 n")]
    [DataRow("-np --archive-browsing n")]
    [DataRow("-np -o - n")]
    [DataRow("-npL -o - n")]
    public async Task Scan_NamesOfAnyBytes_MatchesGdu(string commandLine) => await AssertMatchesGduAsync(MakeNamesOfAnyBytes, commandLine);

    /// <summary>A shell gives both programs their arguments, because .NET cannot hand a byte that is not UTF-8 to a child process (ADR-0423).</summary>
    /// <param name="workingDirectory">The directory both run in, below the tree, as sh reads it.</param>
    /// <param name="arguments">The options and roots, as sh reads them; <c>$d</c> is a directory that is not UTF-8 and <c>$r</c> the one with U+FFFD beside it.</param>
    [TestMethod]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow(".", "-np \"$d\"")]
    [DataRow(".", "-np \"$d/\"")]
    [DataRow(".", "-np \"$PWD/$d\"")]
    [DataRow(".", "-npa \"$d\" \"$r\"")]
    [DataRow(".", "-np \"$d/inner\"")]
    [DataRow(".", "-np \"$(printf 'l\\377')\"")]
    [DataRow(".", "-np -o - \"$d\"")]
    [DataRow(".", "-np \"$(printf 'none\\377')\"")]
    [DataRow(".", "-np \"$(printf '\\377-n')\"")]
    [DataRow(".", "-np -i \"$d\" .")]
    [DataRow(".", "-np -i \"$r\" .")]
    [DataRow(".", "-np -i \"$PWD/$d\" \"$PWD\"")]
    [DataRow(".", "-np --ignore-dirs=\"$d,/proc\" .")]
    [DataRow("\"$d\"", "-np")]
    [DataRow("\"$d\"", "-np .")]
    [DataRow("\"$d\"", "-np -i \"../$d\" ..")]
    public async Task Scan_RootOrIgnoredPathThatIsNotUtf8_MatchesGdu(string workingDirectory, string arguments)
    {
        string gdu = FindGdu();
        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-names-").FullName;
        try
        {
            await RunShellAsync(MakeNamesOfAnyBytes, directory);
            string script = $"d=$(printf 'd\\377'); r=$(printf 'd\\357\\277\\275'); config=$PWD/empty.yaml; cd n; cd {workingDirectory}; exec \"$0\" \"$@\" --config-file \"$config\" {arguments}";

            Assert.AreEqual(await RunAsync("/bin/sh", ["-c", script, gdu], directory), await RunAsync("/bin/sh", ["-c", script, SnipExecutablePath, "disk"], directory));
        }
        finally
        {
            await RunShellAsync("rm -rf n", directory);
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [DataRow("-np u")]
    [DataRow("-npa u")]
    [DataRow("-npL u")]
    [DataRow("-np --show-symlink-target u")]
    [DataRow("-np --sequential --depth 2 u")]
    [DataRow("-np -t 9 u")]
    [DataRow("-np --archive-browsing u")]
    [DataRow("-np -o - u")]
    [DataRow("-npL -o - u")]
    public async Task Scan_OddNamesInUtf8_MatchesGdu(string commandLine) => await AssertMatchesGduAsync(MakeNamesInUtf8, commandLine);

    [TestMethod]
    [DataRow("-np p")]
    [DataRow("-np --depth 2 p")]
    [DataRow("-np p/closed p/listed")]
    [DataRow("-npa p")]
    [DataRow("-npas p")]
    [DataRow("-npa p/closed")]
    [DataRow("-npas p/closed")]
    [DataRow("-npa --depth 2 p")]
    [DataRow("-npa --min-size 1 p")]
    [DataRow("-np -o - p/closed")]
    [DataRow("-np p/ok p/closed")]
    [DataRow("-npa p/ok p/closed")]
    public async Task Scan_ClosedDirectories_MatchesGdu(string commandLine) => await AssertMatchesGduAsync(MakeClosedDirectories, commandLine);

    private static string FindGdu()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        return gdu;
    }

    private async Task AssertMatchesGduAsync(string makeTree, string commandLine)
    {
        string gdu = FindGdu();
        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-names-").FullName;
        try
        {
            await RunShellAsync(makeTree, directory);
            string[] arguments = ["--config-file", "empty.yaml", .. commandLine.Split(' ')];

            Assert.AreEqual(await RunAsync(gdu, arguments, directory), await RunAsync(SnipExecutablePath, ["disk", .. arguments], directory));
        }
        finally
        {
            // .NET cannot delete a name that is not UTF-8.
            await RunShellAsync("if [ -d p ]; then chmod -R u+rwx p; fi; rm -rf n u p", directory);
            Directory.Delete(directory, recursive: true);
        }
    }

    private async Task<string> RunAsync(string program, string[] arguments, string directory)
    {
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand(program, arguments, directory), TestContext.CancellationToken);
        string output = TimeOfWriting().Replace(PerByte(result.StandardOutput.Span), "\"timestamp\":0}", 1);
        return $"{result.ExitCode}\n{output}\n{PerByte(result.StandardError.Span)}";
    }

    // One U+FFFD for each byte that is not UTF-8; .NET's own decoder gives one for a whole character cut short.
    private static string PerByte(ReadOnlySpan<byte> bytes)
    {
        StringBuilder text = new();
        while (!bytes.IsEmpty)
        {
            bool isValid = Rune.DecodeFromUtf8(bytes, out Rune rune, out int length) == System.Buffers.OperationStatus.Done;
            text.Append(isValid ? rune.ToString() : new string('\uFFFD', length));
            bytes = bytes[length..];
        }

        return text.ToString();
    }

    private async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
    }

    [GeneratedRegex("\"timestamp\":[0-9]+}", RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfWriting();
}
