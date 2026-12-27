using System.Diagnostics;
using System.Text;

namespace Snip.Conformance;

/// <summary>
/// Runs the <c>snip</c> executable with an argument or in a working folder that is not UTF-8, beside the file or folder named with U+FFFD
/// that .NET would take for it, and checks that the second is neither read nor written (ADR-0468). Linux only: APFS refuses such names.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Linux)]
public sealed class NotUtf8ArgumentRefusalTests
{
    // $f is a file and $g a folder that are not UTF-8; beside each stands the one named with U+FFFD, whose content says "two".
    private const string Names = "f=$(printf 'd/bad\\377'); g=$(printf 'e/bad\\377'); ";

    private const string MakeTree =
        """
        set -e; mkdir d e
        printf '{"a":"one"}\n' > "$(printf 'd/bad\377')"; printf '{"a":"two"}\n' > "$(printf 'd/bad\357\277\275')"
        mkdir "$(printf 'e/bad\377')" "$(printf 'e/bad\357\277\275')"
        printf '{"a":"one"}\n' > "$(printf 'e/bad\377/f')"; printf '{"a":"two"}\n' > "$(printf 'e/bad\357\277\275/f')"
        """;

    // Every file there is, and what each holds.
    private const string Snapshot = "find d e -type f | LC_ALL=C sort | while IFS= read -r p; do printf '%s=' \"$p\"; cat \"$p\"; done";

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("data -I put '$a=9' \"$f\"", "argument 4 after 'data'")]
    [DataRow("data tee \"$f\"", "argument 2 after 'data'")]
    [DataRow("data cat \"$f\"", "argument 2 after 'data'")]
    [DataRow("view \"$f\"", "argument 1 after 'view'")]
    [DataRow("json . \"$f\"", "argument 2 after 'json'")]
    [DataRow("json -n --slurpfile x \"$f\" '$x'", "argument 4 after 'json'")]
    [DataRow("csv csvcut -c 1 \"$f\"", "argument 4 after 'csv'")]
    [DataRow("disk -npo \"$f\" e", "the file of --output-file")]
    [DataRow("disk -n --log-file=\"$f\" e", "the file of --log-file")]
    public async Task Snip_ArgumentThatIsNotUtf8_IsRefusedAndTheOtherFileLeftAlone(string arguments, string reason) =>
        await AssertRefusedAsync($"exec \"$0\" {arguments}", reason);

    [TestMethod]
    [DataRow("data -I cat f", "the working folder's path")]
    [DataRow("data cat f", "the working folder's path")]
    [DataRow("view f", "the working folder's path")]
    [DataRow("json . f", "the working folder's path")]
    [DataRow("csv csvcut -c 1 f", "the working folder's path")]
    [DataRow("disk -npo out .", "--output-file names a file from a working folder")]
    public async Task Snip_WorkingFolderThatIsNotUtf8_IsRefusedAndTheOtherFolderLeftAlone(string arguments, string reason) =>
        await AssertRefusedAsync($"cd \"$g\"; exec \"$0\" {arguments}", reason);

    [TestMethod]
    [DataRow("view \"$(printf 'd/bad\\357\\277\\275')\"")]
    [DataRow("json -c . \"$(printf 'd/bad\\357\\277\\275')\"")]
    [DataRow("csv csvcut -c 1 \"$(printf 'd/bad\\357\\277\\275')\"")]
    [DataRow("data cat \"$(printf 'd/bad\\357\\277\\275')\"")]
    [DataRow("view \"$(printf 'e/bad\\357\\277\\275/f')\"")]
    public async Task Snip_NameThatReallyHoldsTheReplacementCharacter_IsRead(string arguments)
    {
        (int exitCode, string output, string error) = await InTreeAsync($"exec \"$0\" {arguments}");

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        StringAssert.Contains(output, "two");
    }

    // list, disk and search open a path they are given by its bytes (ADR-0423, ADR-0473): the file that is not UTF-8 holds 12 bytes.
    [TestMethod]
    [DataRow("list -l \"$f\"")]
    [DataRow("search one \"$f\"")]
    [DataRow("search one .", true)]
    [DataRow("disk -np --show-apparent-size \"$g\"")]
    [DataRow("disk -np \"$g\"")]
    [DataRow("disk -npo - \"$g\"")]
    [DataRow("disk -np --show-apparent-size .", true)]
    [DataRow("list", true)]
    public async Task Snip_PathReadByItsBytes_Runs(string arguments, bool inFolder = false)
    {
        (int exitCode, _, string error) = await InTreeAsync($"{(inFolder ? "cd \"$g\"; " : string.Empty)}exec \"$0\" {arguments}");

        Assert.AreEqual((0, string.Empty), (exitCode, error));
    }

    private async Task AssertRefusedAsync(string script, string reason)
    {
        string directory = await MakeTreeAsync();
        try
        {
            (int ExitCode, string Output, string Error) before = await RunAsync(Snapshot, directory);
            (int exitCode, string output, string error) = await RunAsync(Names + script, directory);

            Assert.AreEqual((2, string.Empty), (exitCode, output), error);
            StringAssert.Contains(error, reason);
            Assert.AreEqual(before, await RunAsync(Snapshot, directory));
        }
        finally
        {
            await DeleteTreeAsync(directory);
        }
    }

    private async Task<(int ExitCode, string Output, string Error)> InTreeAsync(string script)
    {
        string directory = await MakeTreeAsync();
        try
        {
            return await RunAsync(Names + script, directory);
        }
        finally
        {
            await DeleteTreeAsync(directory);
        }
    }

    private async Task<string> MakeTreeAsync()
    {
        string directory = Directory.CreateTempSubdirectory("snip-not-utf8-").FullName;
        await RunShellAsync(MakeTree, directory);
        return directory;
    }

    // .NET cannot delete a name that is not UTF-8.
    private async Task DeleteTreeAsync(string directory)
    {
        await RunShellAsync("rm -rf d e", directory);
        Directory.Delete(directory, recursive: true);
    }

    // The arguments are read by sh, because .NET cannot hand a byte that is not UTF-8 to a child process. Latin-1 gives each byte a character.
    private async Task<(int ExitCode, string Output, string Error)> RunAsync(string script, string directory)
    {
        ProcessCommand command = new("/bin/sh", ["-c", script, SnipExecutablePath], directory);
        ProcessResult result = await new ChildProcessRunner().RunAsync(command, TestContext.CancellationToken);
        return (result.ExitCode, Encoding.Latin1.GetString(result.StandardOutput.Span), Encoding.Latin1.GetString(result.StandardError.Span));
    }

    private async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
    }
}
