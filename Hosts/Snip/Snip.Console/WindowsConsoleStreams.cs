using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Console;

/// <summary>The process's standard output and error where they are a Windows console, written through <c>WriteConsoleW</c>.</summary>
[ExcludeFromCodeCoverage(Justification = "Needs a real console; BatWindowsConsoleTextTests runs snip in one, and WindowsConsoleWriterTests cover the writer.")]
internal static class WindowsConsoleStreams
{
    private const int StandardOutput = -11;
    private const int StandardError = -12;

    /// <summary>
    /// Puts a <see cref="WindowsConsoleWriter"/> in place of <see cref="System.Console.Out"/> and <see cref="System.Console.Error"/> where each is
    /// a Windows console, leaving the console's code page as it is. Does nothing off Windows or to a redirected stream (ADR-0485).
    /// </summary>
    public static void WriteAsUtf16()
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        if (!System.Console.IsOutputRedirected)
        {
            System.Console.SetOut(WriterTo(StandardOutput));
        }

        if (!System.Console.IsErrorRedirected)
        {
            System.Console.SetError(WriterTo(StandardError));
        }
    }

    private static WindowsConsoleWriter WriterTo(int standardHandle)
    {
        nint console = GetStdHandle(standardHandle);
        return new WindowsConsoleWriter(text => Write(console, text.Span));
    }

    private static void Write(nint console, ReadOnlySpan<char> text)
    {
        while (!text.IsEmpty)
        {
            if (WriteConsole(console, in MemoryMarshal.GetReference(text), text.Length, out int written, 0) == 0)
            {
                throw new IOException(Marshal.GetPInvokeErrorMessage(Marshal.GetLastPInvokeError()));
            }

            text = text[written..];
        }
    }

    [DllImport("kernel32", ExactSpelling = true, SetLastError = true)]
    private static extern nint GetStdHandle(int standardHandle);

    [DllImport("kernel32", EntryPoint = "WriteConsoleW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern int WriteConsole(nint console, in char text, int length, out int written, nint reserved);
}
