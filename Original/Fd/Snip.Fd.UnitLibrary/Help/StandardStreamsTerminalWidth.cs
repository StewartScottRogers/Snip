using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fd.Help;

/// <summary>
/// The terminal width fd wraps its help at: that of the first of standard output, error and input that is a terminal, so it is
/// known although standard output is a pipe, as in <c>| less</c>.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Asks the real terminal, which the test host does not have.")]
internal static class StandardStreamsTerminalWidth
{
    private const int StandardInput = 0;
    private const int StandardOutput = 1;
    private const int StandardError = 2;

    /// <summary>Asks for the width.</summary>
    /// <returns>The width in columns, or <see langword="null"/> when no stream is a terminal that says its size.</returns>
    public static int? Read() => OperatingSystem.IsWindows() ? ReadOnWindows() : ReadOffWindows();

    private static int? ReadOnWindows()
    {
        try
        {
            // .NET asks the three streams itself, and throws when none is a console.
            return Console.WindowWidth;
        }
        catch (IOException)
        {
            return null;
        }
    }

    // Console.WindowWidth would send the terminal ESC[?1h ESC= first (ADR-0185).
    private static int? ReadOffWindows()
    {
        foreach (int descriptor in (ReadOnlySpan<int>)[StandardOutput, StandardError, StandardInput])
        {
            if (DescribeWindow(descriptor, out WindowSize size) == 0 && size is { Rows: > 0, Columns: > 0 })
            {
                return size.Columns;
            }
        }

        return null;
    }

    // The .NET runtime's own wrapper: ioctl takes variable arguments, which a direct call cannot pass on every platform.
    [DllImport("libSystem.Native", EntryPoint = "SystemNative_GetWindowSize")]
    private static extern int DescribeWindow(nint descriptor, out WindowSize size);

    /// <summary><c>struct winsize</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowSize
    {
        public ushort Rows;
        public ushort Columns;
        public ushort WidthInPixels;
        public ushort HeightInPixels;
    }
}
