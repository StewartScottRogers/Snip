using System.Collections.Frozen;
using System.Diagnostics;
using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Conformance.PseudoTerminal;

/// <summary>
/// The steps <see cref="PtyDriver"/> performs in order while a program runs. Each method adds one step and returns
/// the same script. Prefer <see cref="WaitForText"/> to <see cref="Pause"/>: it ends as soon as the screen is ready
/// and does not depend on the machine's speed. Wait for the program's first screen before the first key.
/// </summary>
public sealed class PtyScript
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan FileInterval = TimeSpan.FromMilliseconds(25);

    // Named as fzf names them in --bind, with the bytes an xterm-256color terminal sends.
    private static readonly FrozenDictionary<string, string> NamedKeys = new Dictionary<string, string>
    {
        ["enter"] = "\r",
        ["esc"] = "\u001b",
        ["tab"] = "\t",
        ["btab"] = "\u001b[Z",
        ["space"] = " ",
        ["bspace"] = "\u007f",
        ["del"] = "\u001b[3~",
        ["up"] = "\u001b[A",
        ["down"] = "\u001b[B",
        ["right"] = "\u001b[C",
        ["left"] = "\u001b[D",
        ["home"] = "\u001b[H",
        ["end"] = "\u001b[F",
        ["page-up"] = "\u001b[5~",
        ["page-down"] = "\u001b[6~",
        ["shift-up"] = "\u001b[1;2A",
        ["shift-down"] = "\u001b[1;2B",
        ["shift-right"] = "\u001b[1;2C",
        ["shift-left"] = "\u001b[1;2D",
    }.ToFrozenDictionary();

    private readonly List<Func<PtySession, CancellationToken, Task>> steps = [];

    /// <summary>Gets how long the program may keep running after the last step before it is killed.</summary>
    public TimeSpan ExitTimeout { get; init; } = DefaultTimeout;

    /// <summary>Gets the steps, in the order they were added.</summary>
    public IReadOnlyList<Func<PtySession, CancellationToken, Task>> Steps => steps;

    /// <summary>
    /// Waits until one row of the screen contains the text. The run fails with the screen in the message when the
    /// time passes or the program exits first.
    /// </summary>
    /// <param name="text">The text, within one row.</param>
    /// <param name="timeout">How long to wait; 10 seconds when null.</param>
    /// <returns>This script.</returns>
    public PtyScript WaitForText(string text, TimeSpan? timeout = null) =>
        WaitForScreen(
            frame => Enumerable.Range(0, frame.Size.Rows).Any(row => frame.RowText(row).Contains(text, StringComparison.Ordinal)),
            $"'{text}'",
            timeout);

    /// <summary>
    /// Waits until the whole screen meets a condition, for a state no single text shows, such as which line is
    /// current. The run fails as for <see cref="WaitForText"/>.
    /// </summary>
    /// <param name="condition">What the screen must show; it only reads the frame it is given.</param>
    /// <param name="expectation">What the condition asks for, to finish "The screen did not show" in a failure message.</param>
    /// <param name="timeout">How long to wait; 10 seconds when null.</param>
    /// <returns>This script.</returns>
    public PtyScript WaitForScreen(Func<ScreenFrame, bool> condition, string expectation, TimeSpan? timeout = null) =>
        Add((session, cancellation) => session.WaitForScreenAsync(condition, expectation, timeout ?? DefaultTimeout, cancellation));

    /// <summary>
    /// Waits until the program has written some bytes to the terminal a number of times since it started, for a screen that
    /// looks the same as an earlier one. The run fails as for <see cref="WaitForText"/>.
    /// </summary>
    /// <param name="bytes">The bytes, such as an escape sequence.</param>
    /// <param name="count">How often they must have been written.</param>
    /// <param name="expectation">What the bytes mean, to finish "The screen did not show" in a failure message.</param>
    /// <param name="timeout">How long to wait; 10 seconds when null.</param>
    /// <returns>This script.</returns>
    public PtyScript WaitForOutput(byte[] bytes, int count, string expectation, TimeSpan? timeout = null) =>
        Add((session, cancellation) => session.WaitForOutputAsync(bytes, count, expectation, timeout ?? DefaultTimeout, cancellation));

    /// <summary>Waits until a file exists, as one a program started by the program under test leaves; it must appear complete, by a rename.</summary>
    /// <param name="path">The file's absolute path.</param>
    /// <param name="timeout">How long to wait; 10 seconds when null.</param>
    /// <returns>This script.</returns>
    public PtyScript WaitForFile(string path, TimeSpan? timeout = null) => Add(async (session, cancellation) =>
    {
        long started = Stopwatch.GetTimestamp();
        while (!File.Exists(path))
        {
            if (Stopwatch.GetElapsedTime(started) > (timeout ?? DefaultTimeout))
            {
                throw new TimeoutException($"{Path.GetFileName(path)} was not written. The screen was:\n{session.CopyScreen()}");
            }

            await Task.Delay(FileInterval, cancellation);
        }
    });

    /// <summary>Creates an empty file, the sign to go on for a command that waits until the file exists.</summary>
    /// <param name="path">The file's absolute path.</param>
    /// <returns>This script.</returns>
    public PtyScript CreateFile(string path) => Add((_, cancellation) => File.WriteAllBytesAsync(path, [], cancellation));

    /// <summary>Sends bytes to the terminal as if typed.</summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>This script.</returns>
    public PtyScript Send(params byte[] bytes) => Add((session, _) =>
    {
        session.Send(bytes);
        return Task.CompletedTask;
    });

    /// <summary>Types text, sent as UTF-8.</summary>
    /// <param name="text">The text.</param>
    /// <returns>This script.</returns>
    public PtyScript Type(string text) => Send(Encoding.UTF8.GetBytes(text));

    /// <summary>
    /// Presses a key by its fzf name: <c>enter</c>, <c>up</c>, <c>page-down</c> and the like, <c>ctrl-a</c> to
    /// <c>ctrl-z</c>, or <c>alt-</c> and one ASCII character.
    /// </summary>
    /// <param name="keyName">The key's name.</param>
    /// <returns>This script.</returns>
    /// <exception cref="ArgumentException">No key has that name.</exception>
    public PtyScript Press(string keyName) => Type(BytesOfKey(keyName));

    /// <summary>
    /// Changes the terminal's size. What was on screen stays there until the program redraws, so next wait for text
    /// that only the redrawn screen can show, such as a separator longer than the old width.
    /// </summary>
    /// <param name="size">The new columns and rows.</param>
    /// <returns>This script.</returns>
    public PtyScript Resize(TerminalSize size) => Add((session, cancellation) => session.ResizeAsync(size, cancellation));

    /// <summary>Waits a fixed time, for a case where nothing on screen shows that the program is ready.</summary>
    /// <param name="duration">The time to wait.</param>
    /// <returns>This script.</returns>
    public PtyScript Pause(TimeSpan duration) => Add((_, cancellation) => Task.Delay(duration, cancellation));

    public static string BytesOfKey(string keyName) => keyName switch
    {
        _ when NamedKeys.TryGetValue(keyName, out string? bytes) => bytes,
        ['c', 't', 'r', 'l', '-', >= 'a' and <= 'z' and char letter] => ((char)(letter & 0x1F)).ToString(),
        ['a', 'l', 't', '-', > ' ' and <= '~' and char character] => $"\u001b{character}",
        _ => throw new ArgumentException($"No key is named '{keyName}'.", nameof(keyName)),
    };

    private PtyScript Add(Func<PtySession, CancellationToken, Task> step)
    {
        steps.Add(step);
        return this;
    }
}
