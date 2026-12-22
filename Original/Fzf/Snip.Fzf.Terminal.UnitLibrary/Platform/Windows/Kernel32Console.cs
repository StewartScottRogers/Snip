using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform.Windows;

/// <summary>The real console, opened as <c>CONIN$</c> and <c>CONOUT$</c> through <c>kernel32</c>.</summary>
[ExcludeFromCodeCoverage(Justification = "Calls the real console functions, which need a console; WindowsTerminalDeviceTests use a fake.")]
internal sealed class Kernel32Console : IWindowsConsole
{
    private const uint GenericReadWrite = 0xC0000000;
    private const uint ShareReadWrite = 0x3;
    private const uint OpenExisting = 3;
    private const uint WaitTimedOut = 0x102;
    private const int LongestWrite = 16 * 1024;
    private const ushort KeyEvent = 1;
    private const uint CtrlHeld = 0x4 | 0x8;

    private readonly SafeFileHandle input;
    private readonly SafeFileHandle output;

    /// <summary>Opens the console.</summary>
    /// <exception cref="IOException">The process has no console.</exception>
    public Kernel32Console()
    {
        input = Open("CONIN$");
        try
        {
            output = Open("CONOUT$");
        }
        catch (IOException)
        {
            input.Dispose();
            throw;
        }
    }

    /// <inheritdoc/>
    public ConsoleInputModes ReadInputMode() => (ConsoleInputModes)ReadMode(input, "CONIN$");

    /// <inheritdoc/>
    public ConsoleOutputModes ReadOutputMode() => (ConsoleOutputModes)ReadMode(output, "CONOUT$");

    /// <inheritdoc/>
    public bool TrySetInputMode(ConsoleInputModes mode) => SetConsoleMode(input, (uint)mode) != 0;

    /// <inheritdoc/>
    public bool TrySetOutputMode(ConsoleOutputModes mode) => SetConsoleMode(output, (uint)mode) != 0;

    /// <inheritdoc/>
    public TerminalSize? ReadWindowSize() => GetConsoleScreenBufferInfo(output, out ScreenBufferInfo info) != 0
        ? new TerminalSize(info.WindowRight - info.WindowLeft + 1, info.WindowBottom - info.WindowTop + 1)
        : null;

    /// <inheritdoc/>
    public IReadOnlyList<ConsoleKeyRecord> ReadKeys(TimeSpan timeout)
    {
        if (WaitForSingleObject(input, (uint)Math.Ceiling(timeout.TotalMilliseconds)) == WaitTimedOut)
        {
            return [];
        }

        InputRecord[] records = new InputRecord[256];
        ThrowIfFailed(ReadConsoleInput(input, records, (uint)records.Length, out uint count), "read the console");
        return [.. records.Take((int)count)
            .Where(record => record.EventType == KeyEvent)
            .Select(record => new ConsoleKeyRecord(record.KeyDown != 0, record.RepeatCount, record.VirtualKey, (char)record.Character, (record.ControlKeys & CtrlHeld) != 0))];
    }

    /// <inheritdoc/>
    public void Write(ReadOnlySpan<char> text)
    {
        while (!text.IsEmpty)
        {
            char[] piece = text[..Math.Min(text.Length, LongestWrite)].ToArray();
            ThrowIfFailed(WriteConsole(output, piece, (uint)piece.Length, out uint written, 0), "write to the console");
            text = text[(int)written..];
        }
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        input.Dispose();
        output.Dispose();
    }

    private static SafeFileHandle Open(string name)
    {
        SafeFileHandle handle = CreateFile(name, GenericReadWrite, ShareReadWrite, 0, OpenExisting, 0, 0);
        if (handle.IsInvalid)
        {
            int error = Marshal.GetLastPInvokeError();
            handle.Dispose();
            throw Failure($"open {name}", error);
        }

        return handle;
    }

    private static uint ReadMode(SafeFileHandle handle, string name)
    {
        ThrowIfFailed(GetConsoleMode(handle, out uint mode), $"read the mode of {name}");
        return mode;
    }

    private static void ThrowIfFailed(int succeeded, string action)
    {
        if (succeeded == 0)
        {
            throw Failure(action, Marshal.GetLastPInvokeError());
        }
    }

    private static IOException Failure(string action, int error) =>
        new($"Cannot {action}: {Marshal.GetPInvokeErrorMessage(error)}");

    [DllImport("kernel32", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(string name, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern int GetConsoleMode(SafeFileHandle handle, out uint mode);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern int SetConsoleMode(SafeFileHandle handle, uint mode);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern int GetConsoleScreenBufferInfo(SafeFileHandle handle, out ScreenBufferInfo info);

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern uint WaitForSingleObject(SafeFileHandle handle, uint milliseconds);

    [DllImport("kernel32", EntryPoint = "ReadConsoleInputW", ExactSpelling = true, SetLastError = true)]
    private static extern int ReadConsoleInput(SafeFileHandle handle, [Out] InputRecord[] records, uint length, out uint count);

    [DllImport("kernel32", EntryPoint = "WriteConsoleW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern int WriteConsole(SafeFileHandle handle, [In] char[] text, uint length, out uint written, nint reserved);

    /// <summary><c>INPUT_RECORD</c> read as its <c>KEY_EVENT_RECORD</c>.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 20)]
    private struct InputRecord
    {
        [FieldOffset(0)]
        public ushort EventType;

        [FieldOffset(4)]
        public int KeyDown;

        [FieldOffset(8)]
        public ushort RepeatCount;

        [FieldOffset(10)]
        public ushort VirtualKey;

        [FieldOffset(14)]
        public ushort Character;

        [FieldOffset(16)]
        public uint ControlKeys;
    }

    /// <summary><c>CONSOLE_SCREEN_BUFFER_INFO</c>, of which only the window is read.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 22)]
    private struct ScreenBufferInfo
    {
        [FieldOffset(10)]
        public short WindowLeft;

        [FieldOffset(12)]
        public short WindowTop;

        [FieldOffset(14)]
        public short WindowRight;

        [FieldOffset(16)]
        public short WindowBottom;
    }
}
