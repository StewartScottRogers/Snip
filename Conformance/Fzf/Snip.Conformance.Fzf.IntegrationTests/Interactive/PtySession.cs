using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Conformance.Fzf.Interactive;

/// <summary>
/// One program running under <c>script</c>: replays its terminal output into an <see cref="AnsiScreen"/> as it
/// arrives, answers its cursor position requests as a terminal does, and sends it keys. Disposing it kills the
/// program if it still runs. <see cref="PtyDriver"/> starts it; the steps of a <see cref="PtyScript"/> act on it.
/// </summary>
internal sealed class PtySession : IAsyncDisposable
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
    private readonly AnsiScreen screen;
    private readonly Lock gate = new();
    private readonly MemoryStream startOutput = new();
    private readonly MemoryStream terminalOutput = new();
    private readonly TaskCompletionSource<int> programStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task<string> scriptErrors;
    private readonly Task reading;
    private TaskCompletionSource screenChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int matchedQueryBytes;
    private bool outputEnded;

    private PtySession(Process scriptProcess, TerminalSize size)
    {
        this.scriptProcess = scriptProcess;
        screen = new AnsiScreen(size);
        scriptErrors = scriptProcess.StandardError.ReadToEndAsync();
        reading = ReadOutputAsync();
    }

    private static ReadOnlySpan<byte> StartReportPrefix => "\u001b]snip-pty;"u8;

    private static ReadOnlySpan<byte> CursorPositionQuery => "\u001b[6n"u8;

    private static ReadOnlySpan<byte> EnterAlternateScreen => "\u001b[?1049h"u8;

    /// <summary>Starts <c>script</c> and waits until the terminal is set up and the program is about to start.</summary>
    /// <param name="startInfo">The <c>script</c> command, whose shell command runs <see cref="StartReportCommand"/>.</param>
    /// <param name="size">The terminal's size.</param>
    /// <param name="cancellation">Stops waiting and kills what was started.</param>
    /// <returns>The running session.</returns>
    public static async Task<PtySession> StartAsync(ProcessStartInfo startInfo, TerminalSize size, CancellationToken cancellation)
    {
        Process process = Process.Start(startInfo) ?? throw new InvalidOperationException("script did not start.");
        PtySession session = new(process, size);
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

    /// <summary>Waits until one row of the screen contains a text, looking only at whole synchronized updates.</summary>
    /// <param name="text">The text.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>A task that ends when the text shows.</returns>
    /// <exception cref="TimeoutException">The text did not appear in time.</exception>
    /// <exception cref="InvalidOperationException">The program exited first.</exception>
    public async Task WaitForTextAsync(string text, TimeSpan timeout, CancellationToken cancellation)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout);
        while (NextScreenChangeUnlessShown(text) is Task change)
        {
            try
            {
                await change.WaitAsync(limit.Token);
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new TimeoutException($"The screen did not show '{text}' within {timeout.TotalSeconds} s. {DescribeScreen()}");
            }
        }
    }

    /// <summary>Sends bytes to the terminal as if typed; bytes sent after the program exited are dropped.</summary>
    /// <param name="bytes">The bytes.</param>
    public void Send(ReadOnlySpan<byte> bytes)
    {
        lock (gate)
        {
            try
            {
                Stream keyboard = scriptProcess.StandardInput.BaseStream;
                keyboard.Write(bytes);
                keyboard.Flush();
            }
            catch (IOException)
            {
                // script has exited: the exit code and screen tell the test what happened.
            }
        }
    }

    /// <summary>Waits for the program to exit.</summary>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>True when it exited in time.</returns>
    public async Task<bool> WaitForExitAsync(TimeSpan timeout, CancellationToken cancellation)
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
    /// kills <c>script</c> too when it does not. A child the program moved to a group of its own is not killed.
    /// </summary>
    /// <returns>A task that ends when <c>script</c> has exited.</returns>
    public async Task KillAsync()
    {
        if (programStarted.Task.IsCompletedSuccessfully)
        {
            int programId = await programStarted.Task;
            if (LeadsGroupStartedByScript(programId))
            {
                _ = SendSignal(-programId, KillSignal);
            }

            if (await WaitForExitAsync(KillTimeout, CancellationToken.None))
            {
                return;
            }
        }

        scriptProcess.Kill();
        await scriptProcess.WaitForExitAsync();
    }

    /// <summary>Reads the terminal output to its end, once the program has exited, and gives the run's result.</summary>
    /// <param name="standardOutput">What the program wrote to standard output.</param>
    /// <param name="wasKilled">Whether <see cref="KillAsync"/> ended the program.</param>
    /// <returns>The result.</returns>
    public async Task<PtyResult> CollectResultAsync(byte[] standardOutput, bool wasKilled)
    {
        await reading;
        byte[] terminalBytes = terminalOutput.ToArray();
        ScreenFrame finalFrame = terminalBytes.AsSpan().IndexOf(EnterAlternateScreen) >= 0 ? screen.AlternateFrame : screen.PrimaryFrame;
        return new PtyResult(scriptProcess.ExitCode, terminalBytes, finalFrame, screen.PrimaryFrame, standardOutput, wasKilled);
    }

    /// <inheritdoc/>
    public async ValueTask DisposeAsync()
    {
        if (!scriptProcess.HasExited)
        {
            await KillAsync();
        }

        await reading;
        await scriptErrors;
        scriptProcess.Dispose();
    }

    // A null task means the text is on screen.
    private Task? NextScreenChangeUnlessShown(string text)
    {
        lock (gate)
        {
            bool isWholeUpdate = outputEnded || !screen.IsSynchronizedOutputActive;
            if (isWholeUpdate && Enumerable.Range(0, screen.Size.Rows).Any(row => screen.Frame.RowText(row).Contains(text, StringComparison.Ordinal)))
            {
                return null;
            }

            return outputEnded
                ? throw new InvalidOperationException($"The program exited before the screen showed '{text}'. {DescribeScreen()}")
                : screenChanged.Task;
        }
    }

    private string DescribeScreen()
    {
        lock (gate)
        {
            return $"The screen was:\n{screen.Frame}";
        }
    }

    private async Task ReadOutputAsync()
    {
        byte[] buffer = new byte[8192];
        int count;
        while ((count = await scriptProcess.StandardOutput.BaseStream.ReadAsync(buffer)) > 0)
        {
            ReceiveOutput(buffer.AsSpan(0, count));
        }

        lock (gate)
        {
            outputEnded = true;
            AnnounceScreenChange();
        }

        if (!programStarted.Task.IsCompleted)
        {
            string output = Encoding.UTF8.GetString(startOutput.ToArray());
            programStarted.TrySetException(new InvalidOperationException($"script did not start the program: {output}{await scriptErrors}"));
        }
    }

    private void ReceiveOutput(ReadOnlySpan<byte> bytes)
    {
        lock (gate)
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

            AnnounceScreenChange();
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

    // Each query is answered with the cursor where it was when the program asked, so the screen is written up to there.
    private void ShowProgramOutput(ReadOnlySpan<byte> bytes)
    {
        terminalOutput.Write(bytes);
        int shown = 0;
        for (int index = 0; index < bytes.Length; index++)
        {
            if (!CompletesCursorPositionQuery(bytes[index]))
            {
                continue;
            }

            screen.Write(bytes[shown..(index + 1)]);
            shown = index + 1;
            Send(Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"\u001b[{screen.CursorRow + 1};{screen.CursorColumn + 1}R")));
        }

        screen.Write(bytes[shown..]);
    }

    // Counts the query's bytes seen so far, so a query split between two reads is still found.
    private bool CompletesCursorPositionQuery(byte next)
    {
        if (next == CursorPositionQuery[matchedQueryBytes])
        {
            matchedQueryBytes++;
        }
        else
        {
            matchedQueryBytes = next == CursorPositionQuery[0] ? 1 : 0;
        }

        if (matchedQueryBytes < CursorPositionQuery.Length)
        {
            return false;
        }

        matchedQueryBytes = 0;
        return true;
    }

    private void AnnounceScreenChange()
    {
        TaskCompletionSource announced = screenChanged;
        screenChanged = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        announced.SetResult();
    }

    // /proc/<pid>/stat is "pid (name) state parent group ...", and the name may itself hold spaces and parentheses.
    private bool LeadsGroupStartedByScript(int processId)
    {
        try
        {
            string status = File.ReadAllText($"/proc/{processId}/stat");
            string[] fields = status[(status.LastIndexOf(')') + 2)..].Split(' ');
            return int.Parse(fields[1], CultureInfo.InvariantCulture) == scriptProcess.Id
                && int.Parse(fields[2], CultureInfo.InvariantCulture) == processId;
        }
        catch (IOException)
        {
            return false;
        }
    }

    [DllImport("libc", EntryPoint = "kill")]
    private static extern int SendSignal(int processId, int signal);
}
