using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs <c>snip disk</c> and the pinned gdu 6.0.0 on Linux and macOS with a named pipe, a socket or a device as a root, alone, through a
/// link and beside a directory, and compares exit code, standard output and standard error. The pipe has no writer, so a program
/// that opened it would wait until the test's time limit.
/// </summary>
[TestClass]
[TestCategory("Integration")]
// Not Windows: it has no mkfifo(1), and no /dev/null to link to.
[OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
public sealed partial class GduPipeRootDifferentialTests
{
    private const int TimeLimitMilliseconds = 120_000;

    private const string MakeTree =
        """
        set -e; : > empty.yaml; mkfifo pipe pipe.zip; mkdir d closed; head -c 5000 /dev/zero > d/f
        mkfifo d/inner; ln -s pipe toPipe; ln -s sock toSocket; ln -s /dev/null toDevice; chmod 000 closed
        """;

    private static readonly string SnipExecutablePath = Path.Combine(AppContext.BaseDirectory, "snip");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [Timeout(TimeLimitMilliseconds, CooperativeCancellation = true)]
    [DataRow("-np pipe")]
    [DataRow("-np sock")]
    [DataRow("-np /dev/null")]
    [DataRow("-np toPipe")]
    [DataRow("-np toSocket")]
    [DataRow("-np toDevice")]
    [DataRow("-n pipe")]
    [DataRow("-np pipe/")]
    [DataRow("-np pipe/x")]
    [DataRow("-npa pipe")]
    [DataRow("-npL toPipe")]
    [DataRow("-nps sock")]
    [DataRow("-npas pipe")]
    [DataRow("-np -t 5 pipe")]
    [DataRow("-npa --depth 2 toDevice")]
    [DataRow("-np --archive-browsing --depth 1 pipe.zip")]
    [DataRow("-np --exclusive-size pipe")]
    [DataRow("-np --until 2020-01-01 pipe")]
    [DataRow("-np --db db.sqlite pipe")]
    [DataRow("-np -o - pipe")]
    [DataRow("-np -o - sock")]
    [DataRow("-np -o - toDevice")]
    [DataRow("-np -o - closed")]
    [DataRow("-np d pipe")]
    [DataRow("-npa toSocket d /dev/null")]
    [DataRow("-np d")]
    public async Task PipeSocketOrDeviceRoot_IsAsGduHasIt(string commandLine)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if (gdu is null)
        {
            Assert.Inconclusive($"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.ps1.");
        }

        string directory = Directory.CreateTempSubdirectory("snip-conformance-gdu-pipe-").FullName;
        using Socket socket = new(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified);
        try
        {
            await RunShellAsync(MakeTree, directory);
            // macOS takes no socket path of 104 bytes or more; under its long temporary directory this one is about 90.
            socket.Bind(new UnixDomainSocketEndPoint(Path.Join(directory, "sock")));
            string[] arguments = ["--config-file", "empty.yaml", .. commandLine.Split(' ')];

            Assert.AreEqual(await RunAsync(gdu, arguments, directory), await RunAsync(SnipExecutablePath, ["disk", .. arguments], directory));
        }
        finally
        {
            await RunShellAsync("chmod 700 closed", directory);
            Directory.Delete(directory, recursive: true);
        }
    }

    private async Task<string> RunAsync(string program, string[] arguments, string directory)
    {
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand(program, arguments, directory), TestContext.CancellationToken);
        File.Delete(Path.Join(directory, "db.sqlite"));
        string output = TimeOfWriting().Replace(Encoding.UTF8.GetString(result.StandardOutput.Span), "\"timestamp\":0}", 1);
        return $"{result.ExitCode}\n{output}\n{Encoding.UTF8.GetString(result.StandardError.Span)}";
    }

    private static async Task RunShellAsync(string script, string directory)
    {
        using Process shell = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", script.ReplaceLineEndings("\n")]) { WorkingDirectory = directory })!;
        await shell.WaitForExitAsync();
        Assert.AreEqual(0, shell.ExitCode);
    }

    [GeneratedRegex("\"timestamp\":[0-9]+}", RegexOptions.CultureInvariant)]
    private static partial Regex TimeOfWriting();
}
