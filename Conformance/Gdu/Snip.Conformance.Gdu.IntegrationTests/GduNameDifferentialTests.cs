using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> and the pinned gdu 6.0.0 on Linux over names of any bytes, and over directories that can be listed but
/// not searched, or not read at all, and compares exit code, standard output and standard error. A listing is compared with each
/// byte that is not UTF-8 read as U+FFFD, which is what snip writes for it (ADR-0297); an export has them so in both.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed partial class GduNameDifferentialTests
{
    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    private const string MakeTree =
        """
        set -e; : > empty.yaml; mkdir n; cd n
        printf 1 > "$(printf 'x\377')"; printf 22 > "$(printf 'x\376')"; printf 333 > "$(printf 'x\357\277\275')"
        printf 4444 > "$(printf 'new\nline')"; printf 55555 > "$(printf 'esc\033[31m')"; printf 666666 > "$(printf 'cut\342\202')"
        printf 7777777 > "$(printf 'sur\355\262\200')"; printf 88888888 > "$(printf '%0255d' 0)"
        mkdir "$(printf 'd\377')" "$(printf 'd\357\277\275')"
        head -c 9000 /dev/zero > "$(printf 'd\377/inner')"; printf 1 > "$(printf 'd\357\277\275/other')"
        ln -s "$(printf 'x\376')" "$(printf 'l\377')"; ln -s . loop; ln -s self self; mkfifo pipe pipe.zip
        cd ..; mkdir -p p/listed/sub p/closed; printf 1 > p/listed/file; printf 1 > p/closed/x; printf 1 > p/ok
        chmod 444 p/listed; chmod 000 p/closed
        """;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("-np n")]
    [DataRow("-npa n")]
    [DataRow("-npL n")]
    [DataRow("-np --show-symlink-target n")]
    [DataRow("-np --sequential --depth 2 n")]
    [DataRow("-np -t 9 n")]
    [DataRow("-np --archive-browsing n")]
    [DataRow("-np -o - n")]
    [DataRow("-npL -o - n")]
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
    public async Task Scan_NamesOfAnyBytesAndClosedDirectories_MatchesGdu(string commandLine)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-names-").FullName;
        try
        {
            await RunShellAsync(MakeTree, directory);
            string[] arguments = ["--config-file", "empty.yaml", .. commandLine.Split(' ')];

            Assert.AreEqual(await RunAsync(gdu, arguments, directory), await RunAsync(SnipExecutablePath, ["disk", .. arguments], directory));
        }
        finally
        {
            // .NET cannot delete a name that is not UTF-8.
            await RunShellAsync("chmod -R u+rwx p; rm -rf n p", directory);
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
