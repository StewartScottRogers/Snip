using System.Diagnostics;
using System.Net.Sockets;
using System.Text;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Gives <c>snip disk --db</c> and the pinned gdu 6.0.0 a path that holds no database of gdu's, and compares exit code, standard
/// output and standard error. After each run everything must be as it was: its kind, inode, mode, size, time and bytes.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class GduDatabasePathDifferentialTests
{
    private const int TimeLimitMilliseconds = 120_000;

    // The pipe has no writer, so a program that opened it would wait until the time limit.
    private const string MakeTree =
        """
        set -e; : > empty.yaml; mkdir d t; head -c 5000 /dev/zero > t/f; mkfifo pipe; echo mine > file; cp file readonly; chmod 444 readonly
        ln -s pipe toPipe; ln -s sock toSocket; ln -s /dev/null toDevice; ln -s none broken; ln -s file toFile; ln -s db toDatabase
        """;

    private const string DescribeTree =
        """
        find . /dev/null -exec stat -c '%n %F %i %a %s %Y %N' {} + | sort; find . -type f -exec cksum {} + | sort
        """;

    private static readonly string SnipExecutablePath =
        Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsWindows() ? "snip.exe" : "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Linux)]
    [DataRow("pipe")]
    [DataRow("sock")]
    [DataRow("toPipe")]
    [DataRow("toSocket")]
    [DataRow("toDevice")]
    [DataRow("broken")]
    [DataRow("toFile")]
    [DataRow("toDatabase")]
    [DataRow("d")]
    [DataRow("file")]
    [DataRow("readonly")]
    [DataRow("pipe/")]
    [DataRow("file/")]
    [DataRow("db/")]
    public async Task PathWithoutADatabase_IsRefusedAsGduDoesAndLeftAsItIs(string path)
    {
        string gdu = GduOrInconclusive();
        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-db-path-").FullName;
        using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await RunShellAsync(MakeTree, directory);
            socket.Bind(new UnixDomainSocketEndPoint(Path.Join(directory, "sock")));
            await RunAsync(gdu, ["-np", "--db", "db", "t"], directory);
            string before = await RunShellAsync(DescribeTree, directory);

            foreach (string options in new[] { "-np", "-n", "-np -r", "-np -f none" })
            {
                string[] arguments = [.. options.Split(' '), "--db", path, "t"];
                string expected = await RunAsync(gdu, arguments, directory);
                Assert.AreEqual(expected, await RunAsync(SnipExecutablePath, arguments, directory), options);
                StringAssert.StartsWith(expected, "1\n", options);
                Assert.AreEqual(before, await RunShellAsync(DescribeTree, directory), options);
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow("NUL")]
    [DataRow(@"t\nul")]
    [DataRow(@"\\.\NUL")]
    [DataRow(" ")]
    public async Task NulDeviceOrOnlySpaces_IsRefusedAsGduDoes(string path)
    {
        string gdu = GduOrInconclusive();
        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-db-path-").FullName;
        try
        {
            Directory.CreateDirectory(Path.Join(directory, "t"));
            await File.WriteAllTextAsync(Path.Join(directory, "empty.yaml"), string.Empty, TestContext.CancellationToken);

            foreach (string options in new[] { "-np", "-np -r" })
            {
                string[] arguments = [.. options.Split(' '), "--db", path, "t"];
                Assert.AreEqual(await RunAsync(gdu, arguments, directory), await RunAsync(SnipExecutablePath, arguments, directory), options);
                Assert.HasCount(2, Directory.GetFileSystemEntries(directory, "*", SearchOption.AllDirectories));
            }
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string GduOrInconclusive()
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        return gdu;
    }

    private async Task<string> RunAsync(string program, string[] arguments, string directory)
    {
        string[] command = program == SnipExecutablePath ? ["disk"] : [];
        ProcessCommand run = new(program, [.. command, "--config-file", "empty.yaml", .. arguments], directory);
        ProcessResult result = await new ChildProcessRunner().RunAsync(run, TestContext.CancellationToken);
        return $"{result.ExitCode}\n{Encoding.UTF8.GetString(result.StandardOutput.Span)}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }

    private async Task<string> RunShellAsync(string script, string directory)
    {
        ProcessStartInfo start = new("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory, RedirectStandardOutput = true };
        using Process shell = Process.Start(start)!;
        string output = await shell.StandardOutput.ReadToEndAsync(TestContext.CancellationToken);
        await shell.WaitForExitAsync(TestContext.CancellationToken);
        Assert.AreEqual(0, shell.ExitCode);
        return output;
    }
}
