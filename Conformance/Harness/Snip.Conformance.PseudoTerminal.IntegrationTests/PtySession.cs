using System.Globalization;
using System.Text;
using Snip.Fzf.Terminal.Model;
using Snip.Fzf.Terminal.Screen;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>
/// One program running in a pseudo-terminal: replays its terminal output into an <see cref="AnsiScreen"/> as it
/// arrives, answers its cursor position requests as a terminal does, and sends it keys. Disposing it kills the
/// program if it still runs. <see cref="ScriptPtySession"/> is the pseudo-terminal of Linux and
/// <see cref="ConPtySession"/> that of Windows; the steps of a <see cref="PtyScript"/> act on either.
/// </summary>
/// <param name="size">The terminal's size at the start.</param>
public abstract class PtySession(TerminalSize size) : IAsyncDisposable
{
    private readonly Lock gate = new();
    private readonly MemoryStream terminalOutput = new();
    private TaskCompletionSource screenChanged = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private AnsiScreen screen = new(size);
    private int matchedQueryBytes;
    private bool outputEnded;

    /// <summary>Gets the program's exit code, once it has exited.</summary>
    public abstract int ExitCode { get; }

    /// <summary>Gets the stream whose bytes the program reads as typed keys.</summary>
    protected abstract Stream Keyboard { get; }

    private static ReadOnlySpan<byte> CursorPositionQuery => "\u001b[6n"u8;

    private static ReadOnlySpan<byte> EnterAlternateScreen => "\u001b[?1049h"u8;

    /// <summary>Waits until the screen meets a condition, looking only at whole synchronized updates.</summary>
    /// <param name="condition">What the screen must show; it only reads the frame it is given.</param>
    /// <param name="expectation">What the condition asks for, to finish "The screen did not show" in a failure message.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>A task that ends when the screen meets the condition.</returns>
    /// <exception cref="TimeoutException">The screen did not meet the condition in time.</exception>
    /// <exception cref="InvalidOperationException">The program exited first.</exception>
    public Task WaitForScreenAsync(Func<ScreenFrame, bool> condition, string expectation, TimeSpan timeout, CancellationToken cancellation) =>
        WaitUntilAsync(() => condition(screen.Frame), expectation, timeout, cancellation);

    /// <summary>Waits until the program has written some bytes a number of times since it started; fails as <see cref="WaitForScreenAsync"/>.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <param name="count">How often they must have been written.</param>
    /// <param name="expectation">What the bytes mean, to finish "The screen did not show" in a failure message.</param>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>A task that ends when they have been written that often.</returns>
    public Task WaitForOutputAsync(byte[] bytes, int count, string expectation, TimeSpan timeout, CancellationToken cancellation) =>
        WaitUntilAsync(() => terminalOutput.GetBuffer().AsSpan(0, (int)terminalOutput.Length).Count(bytes) >= count, expectation, timeout, cancellation);

    // The condition is asked while nothing changes the screen or the output.
    private async Task WaitUntilAsync(Func<bool> condition, string expectation, TimeSpan timeout, CancellationToken cancellation)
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

    /// <summary>Gives the screen as it is now, in a copy that later output does not change.</summary>
    /// <returns>The copy.</returns>
    public ScreenFrame CopyScreen()
    {
        lock (gate)
        {
            ScreenFrame copy = new(screen.Size);
            CopyCells(screen.Frame, copy, firstRow: 0);
            return copy;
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
                Keyboard.Write(bytes);
                Keyboard.Flush();
            }
            catch (IOException)
            {
                // The terminal is gone: the exit code and screen tell the test what happened.
            }
        }
    }

    /// <summary>Changes the terminal's size and tells the program. Does not wait for the program to redraw.</summary>
    /// <param name="size">The new size.</param>
    /// <param name="cancellation">Stops the change.</param>
    /// <returns>A task that ends when the terminal has the new size.</returns>
    /// <exception cref="InvalidOperationException">The size could not be set, as when the program has exited.</exception>
    public abstract Task ResizeAsync(TerminalSize size, CancellationToken cancellation);

    /// <summary>Waits for the program to exit.</summary>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellation">Stops waiting.</param>
    /// <returns>True when it exited in time.</returns>
    public abstract Task<bool> WaitForExitAsync(TimeSpan timeout, CancellationToken cancellation);

    /// <summary>Kills the program and what it started, and waits for its end.</summary>
    /// <returns>A task that ends when it has exited.</returns>
    public abstract Task KillAsync();

    /// <summary>Reads the terminal output to its end, once the program has exited, and gives the run's result.</summary>
    /// <param name="standardOutput">What the program wrote to standard output when that is not the terminal.</param>
    /// <param name="wasKilled">Whether <see cref="KillAsync"/> ended the program.</param>
    /// <returns>The result.</returns>
    public async Task<PtyResult> CollectResultAsync(byte[] standardOutput, bool wasKilled)
    {
        await WaitForOutputEndAsync();
        byte[] terminalBytes = terminalOutput.ToArray();
        ScreenFrame finalFrame = terminalBytes.AsSpan().IndexOf(EnterAlternateScreen) >= 0 ? screen.AlternateFrame : screen.PrimaryFrame;
        return new PtyResult(ExitCode, terminalBytes, finalFrame, screen.PrimaryFrame, standardOutput, wasKilled);
    }

    /// <inheritdoc/>
    public abstract ValueTask DisposeAsync();

    /// <summary>Waits until everything the exited program wrote is on the screen.</summary>
    /// <returns>A task that ends then.</returns>
    protected abstract Task WaitForOutputEndAsync();

    /// <summary>Puts a terminal's output on the screen until it ends.</summary>
    /// <param name="output">The terminal's output.</param>
    /// <returns>A task that ends when the output does.</returns>
    protected async Task ReadOutputAsync(Stream output)
    {
        byte[] buffer = new byte[8192];
        int count;
        while ((count = await output.ReadAsync(buffer)) > 0)
        {
            TakeOutput(buffer.AsSpan(0, count));
        }

        EndOutput();
    }

    /// <summary>As <see cref="ReadOutputAsync"/>, on the calling thread.</summary>
    /// <param name="output">The terminal's output.</param>
    protected void ReadOutput(Stream output)
    {
        byte[] buffer = new byte[8192];
        int count;
        while ((count = output.Read(buffer)) > 0)
        {
            TakeOutput(buffer.AsSpan(0, count));
        }

        EndOutput();
    }

    /// <summary>Takes the next bytes of the terminal's output; <see cref="ShowProgramOutput"/> puts the program's on the screen.</summary>
    /// <param name="bytes">The bytes.</param>
    protected virtual void ReceiveOutput(ReadOnlySpan<byte> bytes) => ShowProgramOutput(bytes);

    /// <summary>Puts program output on the screen, and answers each query with the cursor where it was when the program asked.</summary>
    /// <param name="bytes">The output.</param>
    protected void ShowProgramOutput(ReadOnlySpan<byte> bytes)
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

    /// <summary>Gives the screen a new size; call it before the terminal has it, so everything drawn for the new size lands on it.</summary>
    /// <param name="size">The new size.</param>
    protected void ResizeScreen(TerminalSize size)
    {
        lock (gate)
        {
            screen = CopyToSize(screen, size);
            AnnounceScreenChange();
        }
    }

    /// <summary>Shows the screen in a failure message.</summary>
    /// <returns>A sentence that ends with the screen.</returns>
    protected string DescribeScreen()
    {
        lock (gate)
        {
            return $"The screen was:\n{screen.Frame}";
        }
    }

    private void TakeOutput(ReadOnlySpan<byte> bytes)
    {
        lock (gate)
        {
            ReceiveOutput(bytes);
            AnnounceScreenChange();
        }
    }

    private void EndOutput()
    {
        lock (gate)
        {
            outputEnded = true;
            AnnounceScreenChange();
        }
    }

    // A null task means the condition is met.
    private Task? NextScreenChangeUnlessMet(Func<bool> condition, string expectation)
    {
        lock (gate)
        {
            bool isWholeUpdate = outputEnded || !screen.IsSynchronizedOutputActive;
            if (isWholeUpdate && condition())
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
}
