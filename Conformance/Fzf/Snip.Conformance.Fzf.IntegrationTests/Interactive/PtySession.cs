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
    private readonly Lock gate = new();
    private readonly MemoryStream startOutput = new();
    private readonly MemoryStream terminalOutput = new();
    private readonly TaskCompletionSource<int> programStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task<string> scriptErrors;
    private readonly Task reading;
    private TaskCompletionSource screenChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private AnsiScreen screen;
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

    /// <summary>Waits until the screen meets a condition, looking only at whole synchronized updates.</summary>
    /// <param name="condition">What the screen must show; it only reads the frame it is given.</param>
    /// <param name="expectation">What the condition asks for, to finish "The screen did not show" in a failure message.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>A task that ends when the screen meets the condition.</returns>
    /// <exception cref="TimeoutException">The screen did not meet the condition in time.</exception>
    /// <exception cref="InvalidOperationException">The program exited first.</exception>
    public async Task WaitForScreenAsync(Func<ScreenFrame, bool> condition, string expectation, TimeSpan timeout, CancellationToken cancellation)
    {
        using CancellationTokenSource limit = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        limit.CancelAfter(timeout);
        while (NextScreenChangeUnlessMet(condition, expectation) is Task change)
        {
            try
            {
                await change.WaitAsync(limit.Token);
            }
            catch (OperationCanceledException) when (!cancellation.IsCancellationRequested)
            {
                throw new TimeoutException($"The screen did not show {expectation} within {timeout.TotalSeconds} s. {DescribeScreen()}");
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

    /// <summary>
    /// Changes the terminal's size, for which the kernel sends the program <c>SIGWINCH</c>. Does not wait for the
    /// program to redraw.
    /// </summary>
    /// <param name="size">The new size.</param>
    /// <param name="cancellation">Stops the change.</param>
    /// <returns>A task that ends when the terminal has the new size.</returns>
    /// <exception cref="InvalidOperationException">The size could not be set, as when the program has exited.</exception>
    public async Task ResizeAsync(TerminalSize size, CancellationToken cancellation)
    {
        int programId = await programStarted.Task;
        if (!LeadsGroupStartedByScript(programId))
        {
            throw new InvalidOperationException($"The program exited before the terminal was resized. {DescribeScreen()}");
        }

        // The screen changes first, so everything the program draws for the new size lands on it.
        lock (gate)
        {
            screen = CopyToSize(screen, size);
            AnnounceScreenChange();
        }

        string[] arguments = ["-F", $"/proc/{programId}/fd/2", "rows", size.Rows.ToString(CultureInfo.InvariantCulture), "cols", size.Columns.ToString(CultureInfo.InvariantCulture)];
        ProcessResult result = await new ChildProcessRunner().RunAsync(new ProcessCommand("stty", arguments, Path.GetTempPath()), cancellation);
        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException($"stty did not resize the terminal: {Encoding.UTF8.GetString(result.StandardError.Span)}");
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

    // A null task means the screen meets the condition.
    private Task? NextScreenChangeUnlessMet(Func<ScreenFrame, bool> condition, string expectation)
    {
        lock (gate)
        {
            bool isWholeUpdate = outputEnded || !screen.IsSynchronizedOutputActive;
            if (isWholeUpdate && condition(screen.Frame))
            {
                return null;
            }

            return outputEnded
                ? throw new InvalidOperationException($"The program exited before the screen showed {expectation}. {DescribeScreen()}")
                : screenChanged.Task;
        }
    }

    // As a terminal without reflow: the cells and cursor stay (fzf --height redraws relative to its cursor), and rows
    // scroll off the top when the cursor would fall below the last one. The text style is not carried over, nor the
    // primary screen's cursor while the alternate screen shows.
    private static AnsiScreen CopyToSize(AnsiScreen source, TerminalSize size)
    {
        int scrolledRows = Math.Max(0, source.CursorRow - (size.Rows - 1));
        AnsiScreen target = new(size);
        CopyCells(source.PrimaryFrame, target.PrimaryFrame, source.IsAlternateScreenActive ? 0 : scrolledRows);
        target.Write(EnterAlternateScreen);
        CopyCells(source.AlternateFrame, target.AlternateFrame, source.IsAlternateScreenActive ? scrolledRows : 0);
        if (!source.IsAlternateScreenActive)
        {
            target.Write("\u001b[?1049l"u8);
        }

        target.Write(source.IsAutoWrapEnabled ? "\u001b[?7h"u8 : "\u001b[?7l"u8);
        target.Write(source.IsSynchronizedOutputActive ? "\u001b[?2026h"u8 : "\u001b[?2026l"u8);
        target.Write(Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"\u001b[{source.CursorRow - scrolledRows + 1};{source.CursorColumn + 1}H")));
        return target;
    }

    private static void CopyCells(ScreenFrame source, ScreenFrame target, int firstRow)
    {
        int rows = Math.Min(source.Size.Rows - firstRow, target.Size.Rows);
        for (int row = 0; row < rows; row++)
        {
            for (int column = 0; column < Math.Min(source.Size.Columns, target.Size.Columns); column++)
            {
                ScreenCell cell = source[row + firstRow, column];
                if (cell.Width > 0 && column + cell.Width <= target.Size.Columns)
                {
                    target.Put(row, column, cell);
                }
            }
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
