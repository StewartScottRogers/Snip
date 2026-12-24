using System.Text;

namespace Snip.Conformance.Duff;

/// <summary>
/// Pipes file names through Windows PowerShell 5.1 into <c>snip duplicates</c>. It ends every line in CR LF, and begins
/// with a byte order mark when <c>$OutputEncoding</c> is its UTF-8 (ADR-0382). duff has no Windows build to compare with.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class WindowsPowerShellNamesTests
{
    private const string AccentedName = "caf\u00e9.txt";

    private static readonly FixtureTreeBuilder Fixture = new FixtureTreeBuilder()
        .AddFile("same.txt", "duplicate content\n")
        .AddFile("copy.txt", "duplicate content\n")
        .AddFile("other.txt", "different content\n")
        .AddFile(AccentedName, "different content\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("'same.txt', 'copy.txt', 'other.txt' | & $env:SNIP_TEST_PROGRAM duplicates -f '%n'", DisplayName = "names")]
    [DataRow("& $env:SNIP_TEST_PROGRAM find '^(same|copy|other)' | Sort-Object -Descending | & $env:SNIP_TEST_PROGRAM duplicates -f '%n'", DisplayName = "snip find")]
    [DataRow("$OutputEncoding = [Text.Encoding]::UTF8; 'same.txt', 'copy.txt', 'other.txt' | & $env:SNIP_TEST_PROGRAM duplicates -f '%n'", DisplayName = "byte order mark")]
    public async Task Names_FromWindowsPowerShell_FindTheCluster(string script)
    {
        (int exitCode, string output, string error) = await RunAsync(script);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("2\nsame.txt\ncopy.txt\n", output);
        Assert.AreEqual(0, exitCode);
    }

    // By default Windows PowerShell 5.1 sends '?' for a character outside ASCII, which snip cannot undo.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("$OutputEncoding = [Text.Encoding]::UTF8; ", true)]
    [DataRow("$OutputEncoding = New-Object Text.UTF8Encoding $false; ", true)]
    [DataRow("$OutputEncoding = [Text.Encoding]::ASCII; ", false)]
    public async Task ANameOutsideAscii_IsFoundWhenOutputEncodingIsUtf8(string setting, bool isFound)
    {
        const string Script = "('caf' + [char]0xE9 + '.txt'), 'other.txt' | & $env:SNIP_TEST_PROGRAM duplicates -f '%n'";

        (int exitCode, string output, string error) = await RunAsync(setting + Script);

        Assert.AreEqual(isFound, output.StartsWith("2\n", StringComparison.Ordinal), output);
        Assert.AreEqual(isFound, error.Length == 0, error);
        Assert.AreEqual(0, exitCode);
    }

    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string script)
    {
        DirectoryInfo temporary = Directory.CreateTempSubdirectory("snip-conformance-duff-");
        try
        {
            string directory = Path.Combine(temporary.FullName, "fixture");
            using FixtureTree tree = Fixture.WriteTo(directory);
            string powerShell = Path.Combine(System.Environment.SystemDirectory, "WindowsPowerShell", "v1.0", "powershell.exe");
            ProcessCommand command = new(powerShell, ["-NoProfile", "-NonInteractive", "-Command", script], directory)
            {
                Environment = new Dictionary<string, string?> { ["SNIP_TEST_PROGRAM"] = Path.Combine(AppContext.BaseDirectory, "snip.exe") },
            };
            ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
            return (result.ExitCode, TextOf(result.StandardOutput), TextOf(result.StandardError));
        }
        finally
        {
            temporary.Delete(recursive: true);
        }
    }

    // Windows PowerShell ends the lines it passes on in CR LF too.
    private static string TextOf(ReadOnlyMemory<byte> bytes) => Encoding.UTF8.GetString(bytes.Span).Replace("\r\n", "\n", StringComparison.Ordinal);
}
