using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Gives <c>snip disk -o</c> and the pinned gdu 6.0.0 the same target, each in a tree of its own, and compares exit code, standard
/// output, standard error and what is in the tree afterwards. The times in an export and the number in a temporary file's name are left out.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed partial class GduOutputFileDifferentialTests
{
    private const int TimeLimitMilliseconds = 120_000;

    private const string MakeUnixTree =
        """
        set -e; mkfifo pipe; mkdir closed; echo old > closed/old; echo old > file; cp file readonly; chmod 444 readonly; cp file mode; chmod 4751 mode
        cp file linked; ln linked other; ln -s file toFile; ln -s d/up chain; ln -s ../linked d/up; ln -s readonly toReadonly; ln -s none broken
        ln -s loop loop; ln -s pipe toPipe; ln -s sock toSocket; ln -s d toDirectory; ln -s /dev/stdout toOutput; chmod 555 closed
        """;

    private const string DescribeUnixTree = "find . ! -name . -printf '%p %y %m %n %l\\n' | sort";

    private static readonly string LongName = new('n', 250);

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("new.json")]
    [DataRow("./new.json")]
    [DataRow("d/new.json")]
    [DataRow("old.json")]
    [DataRow("t/old.json")]
    [DataRow("LONG")]
    [DataRow("d")]
    [DataRow("d/")]
    [DataRow(".")]
    [DataRow("no/new.json")]
    [DataRow("no//sub/../new.json")]
    [DataRow("no/")]
    [DataRow("old.json/x")]
    [DataRow("old.json/")]
    [DataRow("-")]
    public Task Target_OnAnySystem_IsWrittenOrRefusedAsByGdu(string target) => AssertMatchesAsync(target, isPipeRead: false);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("sock", false)]
    [DataRow("toSocket", false)]
    [DataRow("toFile", false)]
    [DataRow("chain", false)]
    [DataRow("broken", false)]
    [DataRow("loop", false)]
    [DataRow("toDirectory", false)]
    [DataRow("readonly", false)]
    [DataRow("d/../toReadonly", false)]
    [DataRow("mode", false)]
    [DataRow("linked", false)]
    [DataRow("closed/old", false)]
    [DataRow("closed/new", false)]
    [DataRow("pipe/", false)]
    [DataRow("/dev/stdout", false)]
    [DataRow("toOutput", false)]
    [DataRow("pipe", true)]
    [DataRow("toPipe", true)]
    public Task Target_OnLinux_IsWrittenOrRefusedAsByGdu(string target, bool isPipeRead) => AssertMatchesAsync(target, isPipeRead);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("NUL")]
    [DataRow(@"d\nul")]
    [DataRow("NUL.json")]
    [DataRow("OLD.json")]
    [DataRow("READONLY")]
    [DataRow("a?b")]
    [DataRow(" ")]
    [DataRow(@"\")]
    public Task Target_OnWindows_IsWrittenOrRefusedAsByGdu(string target) => AssertMatchesAsync(target, isPipeRead: false);

    // Before there is something to write a pipe is not opened, so nothing waits for its reader.
    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("none")]
    [DataRow("file")]
    public Task PipeWithoutAReader_RootThatIsNotExported_IsNotOpened(string root) => AssertMatchesAsync("pipe", isPipeRead: false, root);

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("new.json")]
    [DataRow("d")]
    [DataRow("no/new.json")]
    [DataRow("db.sqlite")]
    public Task Target_WithADatabase_IsWrittenOrRefusedAsByGdu(string target) => AssertMatchesAsync(target, isPipeRead: false, "t", "--db", "db.sqlite");

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("d")]
    [DataRow("no/new.json")]
    public Task Target_OfAStoredScan_IsRefusedAsByGdu(string target) => AssertMatchesAsync(target, isPipeRead: false, "t", "--db", "stored.sqlite", "-r");

    private static string GduOrInconclusive()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        return gdu;
    }

    private async Task AssertMatchesAsync(string target, bool isPipeRead, string root = "t", params string[] options)
    {
        string gdu = GduOrInconclusive();
        string[] arguments = ["-np", .. options, "-o", target.Replace("LONG", LongName, StringComparison.Ordinal), root];
        Assert.AreEqual(await RunInATreeAsync(gdu, gdu, arguments, isPipeRead), await RunInATreeAsync(SnipExecutablePath, gdu, arguments, isPipeRead));
    }

    private async Task<string> RunInATreeAsync(string program, string gdu, string[] arguments, bool isPipeRead)
    {
        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-output-").FullName;
        using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await MakeTreeAsync(directory, gdu, socket);
            using Process? reader = isPipeRead ? StartShell("cat pipe > got", directory) : null;
            string answer = await RunAsync(program, arguments, directory);
            if (reader is not null)
            {
                await reader.WaitForExitAsync(TestContext.CancellationToken);
            }

            return Comparable(answer + await DescribeAsync(directory), directory);
        }
        finally
        {
            await DeleteAsync(directory);
        }
    }

    private async Task MakeTreeAsync(string directory, string gdu, Socket socket)
    {
        Directory.CreateDirectory(Path.Join(directory, "d"));
        Directory.CreateDirectory(Path.Join(directory, "t"));
        await File.WriteAllTextAsync(Path.Join(directory, "empty.yaml"), string.Empty, TestContext.CancellationToken);
        await File.WriteAllBytesAsync(Path.Join(directory, "t", "f"), new byte[5000], TestContext.CancellationToken);
        await RunAsync(gdu, ["-np", "--db", "stored.sqlite", "t"], directory);
        foreach (string name in new[] { "old.json", Path.Join("t", "old.json"), LongName })
        {
            await File.WriteAllTextAsync(Path.Join(directory, name), new string('x', 9000), TestContext.CancellationToken);
        }

        if (OperatingSystem.IsWindows())
        {
            await File.WriteAllTextAsync(Path.Join(directory, "readonly"), "old", TestContext.CancellationToken);
            File.SetAttributes(Path.Join(directory, "readonly"), FileAttributes.ReadOnly);
        }
        else if (OperatingSystem.IsLinux())
        {
            await RunShellAsync(MakeUnixTree, directory);
            socket.Bind(new UnixDomainSocketEndPoint(Path.Join(directory, "sock")));
        }
    }

    private async Task<string> DescribeAsync(string directory)
    {
        StringBuilder text = new(OperatingSystem.IsLinux() ? await RunShellAsync(DescribeUnixTree, directory) : string.Empty);
        foreach (string path in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            // Neither a pipe nor a socket can be read, and a database's bytes are not gdu's (ADR-0205).
            bool isRead = new FileInfo(path) is { Length: > 0, LinkTarget: null } && !path.EndsWith(".sqlite", StringComparison.Ordinal);
            text.Append(path).Append(": ").Append(isRead ? await File.ReadAllTextAsync(path, TestContext.CancellationToken) : "not read").Append('\n');
        }

        return text.ToString();
    }

    private async Task DeleteAsync(string directory)
    {
        if (OperatingSystem.IsWindows())
        {
            File.SetAttributes(Path.Join(directory, "readonly"), FileAttributes.Normal);
        }
        else if (OperatingSystem.IsLinux())
        {
            await RunShellAsync("chmod 755 closed", directory);
        }

        Directory.Delete(directory, recursive: true);
    }

    private async Task<string> RunAsync(string program, string[] arguments, string directory)
    {
        string[] command = program == SnipExecutablePath ? ["disk"] : [];
        ProcessCommand run = new(program, [.. command, "--config-file", "empty.yaml", .. arguments], directory);
        ProcessResult result = await new ChildProcessRunner().RunAsync(run, TestContext.CancellationToken);
        return $"{result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}\n";
    }

    private async Task<string> RunShellAsync(string script, string directory)
    {
        using Process shell = StartShell(script, directory);
        string output = await shell.StandardOutput.ReadToEndAsync(TestContext.CancellationToken);
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
        return output;
    }

    private static Process StartShell(string script, string directory) =>
        Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory, RedirectStandardOutput = true })!;

    private static string Comparable(string text, string directory)
    {
        string escaped = directory.Replace(@"\", @"\\", StringComparison.Ordinal);
        string inTree = text.Replace(escaped, "TREE", StringComparison.Ordinal).Replace(directory, "TREE", StringComparison.Ordinal);
        return TemporaryNumber().Replace(Time().Replace(inTree, "$1:0"), ".N.tmp");
    }

    [GeneratedRegex("(\"timestamp\"|\"mtime\"):[0-9]+")]
    private static partial Regex Time();

    [GeneratedRegex(@"\.[0-9]+\.tmp")]
    private static partial Regex TemporaryNumber();
}
