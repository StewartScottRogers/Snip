using System.Text;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>
/// The Windows console with VT input and output on, so that it reads and writes what a Unix terminal does. Text
/// passes as UTF-16 through the console's own functions, so the console's code pages do not matter.
/// </summary>
internal sealed class WindowsTerminalDevice : ITerminalDevice
{
    /// <summary>How often the window's size is compared: Windows has no signal for a change.</summary>
    internal static readonly TimeSpan SizePollInterval = TimeSpan.FromMilliseconds(100);

    /// <summary>
    /// fzf's input flags (<c>consoleFlagsInput</c> in <c>src/tui/light_windows.go</c>, MIT) without
    /// <c>ENABLE_PROCESSED_INPUT</c>, so ctrl-c arrives as a key as it does on Unix.
    /// </summary>
    internal const ConsoleInputModes RawInput = ConsoleInputModes.VirtualTerminal | ConsoleInputModes.Extended;

    /// <summary>fzf's output flags (<c>consoleFlagsOutput</c>).</summary>
    internal const ConsoleOutputModes RawOutput = ConsoleOutputModes.VirtualTerminal | ConsoleOutputModes.Processed | ConsoleOutputModes.NoNewlineAutoReturn;

    private readonly IWindowsConsole console;
    private readonly TimeProvider timeProvider;
    private readonly ConsoleInputModes savedInput;
    private readonly ConsoleOutputModes savedOutput;
    private readonly Encoder inputEncoder = new UTF8Encoding().GetEncoder();
    private readonly Decoder outputDecoder = new UTF8Encoding().GetDecoder();
    private readonly Lock modeGate = new();
    private bool isRaw;

    /// <summary>Saves the console's modes.</summary>
    /// <param name="console">The open console, which this closes when disposed.</param>
    /// <param name="timeProvider">The clock of the size polling.</param>
    /// <exception cref="IOException">The modes cannot be read.</exception>
    public WindowsTerminalDevice(IWindowsConsole console, TimeProvider timeProvider)
    {
        this.console = console;
        this.timeProvider = timeProvider;
        savedOutput = console.ReadOutputMode();
        savedInput = console.ReadInputMode();
    }

    /// <inheritdoc/>
    public void EnterRawMode()
    {
        lock (modeGate)
        {
            isRaw = true;
            if (!console.TrySetOutputMode(RawOutput) || !console.TrySetInputMode(RawInput))
            {
                throw new IOException("The console does not support virtual terminal sequences.");
            }
        }
    }

    /// <inheritdoc/>
    public void RestoreMode()
    {
        lock (modeGate)
        {
            isRaw = false;
            console.TrySetOutputMode(savedOutput);
            console.TrySetInputMode(savedInput);
        }
    }

    /// <inheritdoc/>
    public TerminalSize? ReadSize() => console.ReadWindowSize();

    /// <inheritdoc/>
    public byte[] Read(TimeSpan timeout)
    {
        IReadOnlyList<ConsoleKeyRecord> keys = console.ReadKeys(timeout);
        if (keys.Count > 0)
        {
            KeepRawInput();
        }

        char[] typed = [.. keys.Where(key => key.TypesCharacter).SelectMany(key => Enumerable.Repeat(key.Character, key.RepeatCount))];
        byte[] bytes = new byte[inputEncoder.GetByteCount(typed, flush: false)];
        inputEncoder.GetBytes(typed, bytes, flush: false);
        return bytes;
    }

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<byte> bytes)
    {
        char[] text = new char[outputDecoder.GetCharCount(bytes, flush: false)];
        outputDecoder.GetChars(bytes, text, flush: false);
        console.Write(text);
    }

    /// <inheritdoc/>
    public IDisposable WatchSize(Action sizeMayHaveChanged) =>
        timeProvider.CreateTimer(_ => sizeMayHaveChanged(), null, SizePollInterval, SizePollInterval);

    /// <inheritdoc/>
    public void Dispose() => console.Dispose();

    /// <summary>Sets the input mode again after a read, as fzf does: something under PSReadLine turns VT input off.</summary>
    private void KeepRawInput()
    {
        lock (modeGate)
        {
            if (isRaw)
            {
                console.TrySetInputMode(RawInput);
            }
        }
    }
}
