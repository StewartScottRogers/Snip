using System.Diagnostics;
using System.Globalization;
using System.Text;
using Snip.Conformance.PseudoTerminal;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.Gdu;

/// <summary>
/// Runs the pinned gdu 6.0.0 and then <c>snip disk</c> on one temporary tree in a Linux pseudo-terminal, with stand-ins for the
/// programs the keys b and o start. A stand-in writes down its arguments, directory and streams, and starts nothing.
/// </summary>
/// <remarks>
/// No real opener or shell can be reached: <c>PATH</c> holds only the folder of the stand-in <c>xdg-open</c>, <c>SHELL</c> names a
/// stand-in too, and there is no display and no <c>BROWSER</c>. The home directory and config file are in the temporary directory.
/// That folder also has the system's <c>stty</c>, which snip sets the terminal with, and a <c>touch</c>, so that a name which
/// ran as a command would leave a file.
/// </remarks>
internal sealed class GduLaunch : IAsyncDisposable
{
    /// <summary>What the stand-in shell writes on the terminal before it reads a line from it.</summary>
    public const string ShellPrompt = "stand-in shell waits";

    /// <summary>How long a wait may take on a busy computer.</summary>
    public static readonly TimeSpan Patience = TimeSpan.FromSeconds(60);

    // Wide enough for every message and path in one line.
    private static readonly TerminalSize Size = new(Columns: 200, Rows: 24);

    // Everything is read before a file is made of it, and the file gets its name last, so that it is never seen half written.
    // The kernel gives a script's command line as its interpreter, its path and its arguments, each ended by a zero byte.
    private const string WriteRecord =
        """
        #!/bin/sh
        PATH=/usr/bin:/bin
        streams=$(readlink "/proc/$$/fd/0"; readlink "/proc/$$/fd/1"; readlink "/proc/$$/fd/2")
        typed=
        number=1
        while [ -e "$STAND_IN_RECORDS/$number" ]; do number=$((number + 1)); done

        """;

    private const string KeepRecord =
        """

        { cat "/proc/$$/cmdline"; printf '|'; readlink -z "/proc/$$/cwd"; printf '|%s|%s' "$streams" "$typed"; } > "$STAND_IN_RECORDS/unfinished"
        mv "$STAND_IN_RECORDS/unfinished" "$STAND_IN_RECORDS/$number"

        """;

    private readonly string temporary = Directory.CreateTempSubdirectory("snip-gdu-launch-").FullName;
    private readonly string gdu;
    private readonly CancellationToken cancellation;

    private GduLaunch(string gdu, CancellationToken cancellation)
    {
        this.gdu = gdu;
        this.cancellation = cancellation;
    }

    /// <summary>Gets the tree both programs list, and run in.</summary>
    public string TreePath => Path.Combine(temporary, "tree");

    /// <summary>Gets the stand-in shell that prompts, reads a line and writes its record.</summary>
    public string ShellPath => Path.Combine(temporary, "shells", "shell");

    /// <summary>Gets a stand-in shell that ends itself with <c>SIGKILL</c>.</summary>
    public string KilledShellPath => Path.Combine(temporary, "shells", "killed-shell");

    /// <summary>Gets the stand-in opener.</summary>
    public string OpenerPath => Path.Combine(temporary, "path", "xdg-open");

    private string RecordsPath => Path.Combine(temporary, "records");

    /// <summary>Makes the stand-ins and the tree, or ends the test Inconclusive where gdu or the pseudo-terminal is missing.</summary>
    /// <param name="makeTree">A shell script that fills the tree, run in it.</param>
    /// <param name="cancellation">Ends the waits.</param>
    /// <returns>The place both programs run in; disposing it deletes it.</returns>
    public static async Task<GduLaunch> CreateAsync(string makeTree, CancellationToken cancellation)
    {
        string? gdu = UpstreamEnvironment.Find("gdu", Environment.GetEnvironmentVariable);
        if ((gdu is null ? $"gdu is not installed: set {UpstreamEnvironment.VariableName("gdu")} with Set-DifferentialEnvironment.sh." : PtyDriver.FindUnavailableReason()) is string reason)
        {
            Assert.Inconclusive(reason);
        }

        GduLaunch launch = new(gdu!, cancellation);
        try
        {
            foreach (string folder in new[] { "tree", "path", "shells", "home", "records" })
            {
                Directory.CreateDirectory(Path.Combine(launch.temporary, folder));
            }

            File.WriteAllText(Path.Combine(launch.temporary, "gdu.yaml"), "no-delete: true\nno-view-file: true\n");
            WriteProgram(launch.OpenerPath, WriteRecord + KeepRecord);
            WriteProgram(launch.ShellPath, WriteRecord + $"printf '{ShellPrompt}\\n'\nIFS= read -r typed" + KeepRecord);
            WriteProgram(Path.Combine(launch.temporary, "path", "touch"), "#!/bin/sh\n: > \"$1\"\n");
            File.CreateSymbolicLink(Path.Combine(launch.temporary, "path", "stty"), "/usr/bin/stty");
            WriteProgram(launch.KilledShellPath, "#!/bin/sh\nkill -KILL $$\n");
            await RunShellAsync(makeTree, launch.TreePath, cancellation);
            return launch;
        }
        catch
        {
            await launch.DisposeAsync();
            throw;
        }
    }

    /// <summary>Writes a script anyone here may run.</summary>
    /// <param name="path">Its path.</param>
    /// <param name="text">Its text.</param>
    public static void WriteProgram(string path, string text)
    {
        File.WriteAllText(path, text.ReplaceLineEndings("\n"));
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>Gives the path of the record a stand-in writes.</summary>
    /// <param name="number">Which record of the run, from 1.</param>
    /// <returns>The absolute path.</returns>
    public string RecordPath(int number) => Path.Combine(RecordsPath, number.ToString(CultureInfo.InvariantCulture));

    /// <summary>Runs gdu on the tree.</summary>
    /// <param name="arguments">The options and roots.</param>
    /// <param name="script">The keys.</param>
    /// <param name="wrapper">Variables to set, and a program that gets gdu's command line as its last arguments and runs it; none by default.</param>
    /// <returns>What it showed and what the stand-ins wrote down.</returns>
    public Task<GduLaunchResult> RunGduAsync(string[] arguments, PtyScript script, params string[] wrapper) => RunAsync([.. wrapper, gdu], arguments, script);

    /// <summary>Runs <c>snip disk</c> on the tree.</summary>
    /// <param name="arguments">The options and roots.</param>
    /// <param name="script">The keys.</param>
    /// <param name="wrapper">As for <see cref="RunGduAsync"/>.</param>
    /// <returns>What it showed and what the stand-ins wrote down.</returns>
    public Task<GduLaunchResult> RunSnipAsync(string[] arguments, PtyScript script, params string[] wrapper) =>
        RunAsync([.. wrapper, Path.Combine(AppContext.BaseDirectory, "snip"), "disk"], arguments, script);

    /// <summary>Lists every file under the tree by the bytes of its path.</summary>
    /// <returns>The paths, each byte a character.</returns>
    public Task<string> ListTreeAsync() => RunShellAsync("find . -print0 | sort -z", TreePath, cancellation);

    /// <summary>Deletes the temporary directory.</summary>
    /// <returns>A task that ends then.</returns>
    public async ValueTask DisposeAsync()
    {
        // .NET cannot delete a name that is not UTF-8.
        await RunShellAsync("rm -rf tree", temporary, CancellationToken.None);
        Directory.Delete(temporary, recursive: true);
    }

    private async Task<GduLaunchResult> RunAsync(string[] program, string[] arguments, PtyScript script)
    {
        // env sets these two, not the pseudo-terminal's own environment: the driver itself runs SHELL and finds stty in PATH.
        string[] start = ["PATH=" + Path.GetDirectoryName(OpenerPath), "SHELL=" + ShellPath, .. program, "--config-file", Path.Combine(temporary, "gdu.yaml"), "--no-confirm-quit", .. arguments];
        ProcessCommand command = new("/usr/bin/env", start, TreePath)
        {
            Environment = new Dictionary<string, string?>
            {
                ["HOME"] = Path.Combine(temporary, "home"),
                ["XDG_CONFIG_HOME"] = null,
                ["STAND_IN_RECORDS"] = RecordsPath,
                ["DISPLAY"] = null,
                ["WAYLAND_DISPLAY"] = null,
                ["BROWSER"] = null,
                ["BLOCK_SIZE"] = null,
                ["BLOCKSIZE"] = null,
            },
        };
        Directory.Delete(RecordsPath, recursive: true);
        Directory.CreateDirectory(RecordsPath);
        PtyResult result = await new PtyDriver(Size) { StandardInputIsTerminal = true, StandardOutputIsTerminal = true }.RunAsync(command, script, cancellation);
        string[] records = [.. Directory.EnumerateFiles(RecordsPath).Order(StringComparer.Ordinal).Select(path => Encoding.Latin1.GetString(File.ReadAllBytes(path)))];
        return new GduLaunchResult(result, records);
    }

    private static async Task<string> RunShellAsync(string script, string directory, CancellationToken cancellation)
    {
        ProcessStartInfo start = new("/bin/sh", ["-c", "set -e\n" + script.ReplaceLineEndings("\n")])
        {
            WorkingDirectory = directory,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.Latin1,
        };
        using Process shell = Process.Start(start)!;
        string output = await shell.StandardOutput.ReadToEndAsync(cancellation);
        await shell.WaitForExitAsync(cancellation);
        Assert.AreEqual(0, shell.ExitCode, script);
        return output;
    }
}
