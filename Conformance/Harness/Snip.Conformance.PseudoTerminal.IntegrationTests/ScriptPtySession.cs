using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>One program running under util-linux's <c>script</c>, on Linux. <see cref="PtyDriver"/> starts it.</summary>
internal sealed class ScriptPtySession : PtySession
{
    /// <summary>
    /// The shell command that reports the shell's process ID on the terminal just before it becomes the program.
    /// Everything up to the report is dropped from the program's output.
    /// </summary>
    public const string StartReportCommand = @"printf '\033]snip-pty;%d\007' $$";

    private const int KillSignal = 9;
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan KillTimeout = TimeSpan.FromSeconds(5);

    private readonly Process scriptProcess;
    private readonly MemoryStream startOutput = new();
    private readonly TaskCompletionSource<int> programStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task<string> scriptErrors;
    private readonly Task reading;

    private ScriptPtySession(Process scriptProcess, TerminalSize size)
        : base(size)
    {
        this.scriptProcess = scriptProcess;
        scriptErrors = scriptProcess.StandardError.ReadToEndAsync();
        reading = ReadScriptOutputAsync();
    }

    /// <inheritdoc/>
    public override int ExitCode => scriptProcess.ExitCode;

    /// <inheritdoc/>
    protected override Stream Keyboard => scriptProcess.StandardInput.BaseStream;

    private static ReadOnlySpan<byte> StartReportPrefix => "\u001b]snip-pty;"u8;

    /// <summary>Starts <c>script</c> and waits until the terminal is set up and the program is about to start.</summary>
    /// <param name="startInfo">The <c>script</c> command, whose shell command runs <see cref="StartReportCommand"/>.</param>
    /// <param name="size">The terminal's size.</param>
    /// <param name="cancellation">Stops waiting and kills what was started.</param>
    /// <returns>The running session.</returns>
    public static async Task<ScriptPtySession> StartAsync(ProcessStartInfo startInfo, TerminalSize size, CancellationToken cancellation)
    {
        Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("script did not start.");
        ScriptPtySession session = new(process, size);
        try
        {
            await session.programStarted.Task.WaitAsync(StartTimeout, cancellation);
            return session;
        }
        catch
        {
            await session.DisposeAsync();
            throw;
        }
    }

    /// <summary>Changes the terminal's size, for which the kernel sends the program <c>SIGWINCH</c>.</summary>
    /// <inheritdoc/>
    public override async Task ResizeAsync(TerminalSize size, CancellationToken cancellation)
    {
        int programId = await programStarted.Task;
        if (!LeadsGroupStartedByScript(programId))
        {
            throw new InvalidOperationException($"The program exited before the terminal was resized. {DescribeScreen()}");
        }

        ResizeScreen(size);
        string[] arguments = ["-F", $"/proc/{programId}/fd/2", "rows", size.Rows.ToString(CultureInfo.InvariantCulture), "cols", size.Columns.ToString(CultureInfo.InvariantCulture)];
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand("stty", arguments, Path.GetTempPath()), cancellation);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"stty did not resize the terminal: {Encoding.UTF8.GetString(result.StandardError.Span)}");
        }
    }

    /// <inheritdoc/>
    public override async Task<bool> WaitForExitAsync(TimeSpan timeout, CancellationToken cancellation)
    {
        try
        {
            await scriptProcess.WaitForExitAsync(cancellation).WaitAsync(timeout, cancellation);
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Kills the program's process group, which <c>script</c> made for it, and waits for <c>script</c> to exit;
    /// kills <c>script</c> too when it does not. What the program moved to other groups, as a shell with job control does, is
    /// killed too, stopped or not, unless it left the terminal's session.
    /// </summary>
    /// <returns>A task that ends when <c>script</c> has exited.</returns>
    public override async Task KillAsync()
    {
        if (programStarted.Task.IsCompletedSuccessfully)
        {
            int programId = await programStarted.Task;
            if (LeadsGroupStartedByScript(programId))
            {
                int[] members = ProcessesInSession(programId);
                _ = SendSignal(-programId, KillSignal);
                foreach (int member in members)
                {
                    _ = SendSignal(member, KillSignal);
                }
            }

            if (await WaitForExitAsync(KillTimeout, CancellationToken.None))
            {
                return;
            }
        }

        scriptProcess.Kill();
        await scriptProcess.WaitForExitAsync();
    }

    /// <inheritdoc/>
    public override async ValueTask DisposeAsync()
    {
        if (!scriptProcess.HasExited)
        {
            await KillAsync();
        }

        await reading;
        await scriptErrors;
        scriptProcess.Dispose();
    }

    /// <inheritdoc/>
    protected override Task WaitForOutputEndAsync() => reading;

    /// <inheritdoc/>
    protected override void ReceiveOutput(ReadOnlySpan<byte> bytes)
    {
        if (programStarted.Task.IsCompleted)
        {
            ShowProgramOutput(bytes);
        }
        else
        {
            startOutput.Write(bytes);
            ReadStartReport(startOutput.ToArray());
        }
    }

    private async Task ReadScriptOutputAsync()
    {
        await ReadOutputAsync(scriptProcess.StandardOutput.BaseStream);
        if (!programStarted.Task.IsCompleted)
        {
            string output = Encoding.UTF8.GetString(startOutput.ToArray());
            programStarted.TrySetException(new InvalidOperationException($"script did not start the program: {output}{await scriptErrors}"));
        }
    }

    private void ReadStartReport(ReadOnlySpan<byte> output)
    {
        int prefix = output.IndexOf(StartReportPrefix);
        if (prefix < 0)
        {
            return;
        }

        ReadOnlySpan<byte> report = output[(prefix + StartReportPrefix.Length)..];
        int end = report.IndexOf((byte)'\a');
        if (end >= 0)
        {
            programStarted.SetResult(int.Parse(report[..end], CultureInfo.InvariantCulture));
            ShowProgramOutput(report[(end + 1)..]);
        }
    }

    private static int[] ProcessesInSession(int sessionId) =>
    [
        .. Directory.EnumerateDirectories("/proc")
            .Select(folder => int.TryParse(Path.GetFileName(folder), NumberStyles.None, CultureInfo.InvariantCulture, out int processId) ? processId : 0)
            .Where(processId => processId != 0 && ReadStatus(processId) is { } status && status.Session == sessionId),
    ];

    private bool LeadsGroupStartedByScript(int processId) =>
        ReadStatus(processId) is { } status && status.Parent == scriptProcess.Id && status.Group == processId;

    // /proc/<pid>/stat is "pid (name) state parent group session ...", and the name may itself hold spaces and parentheses.
    private static (int Parent, int Group, int Session)? ReadStatus(int processId)
    {
        try
        {
            string status = File.ReadAllText($"/proc/{processId}/stat");
            string[] fields = status[(status.LastIndexOf(')') + 2)..].Split(' ');
            return (int.Parse(fields[1], CultureInfo.InvariantCulture), int.Parse(fields[2], CultureInfo.InvariantCulture), int.Parse(fields[3], CultureInfo.InvariantCulture));
        }
        catch (IOException)
        {
            // It has ended.
            return null;
        }
    }

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int SendSignal(int processId, int signal);
}
