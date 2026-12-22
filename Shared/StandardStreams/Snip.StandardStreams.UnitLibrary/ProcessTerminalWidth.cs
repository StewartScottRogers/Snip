using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.StandardStreams;

/// <summary>
/// The width of the terminal standard output writes to. <see cref="Console.WindowWidth"/> tells it too, but off Windows makes
/// .NET send the terminal <c>ESC[?1h ESC=</c> first (ADR-0183).
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Asks the real terminal, which the test host does not have.")]
public static class ProcessTerminalWidth
{
    private const int StandardOutput = 1;

    /// <summary>Asks the terminal of standard output for its width.</summary>
    /// <returns>The width in columns, or <see langword="null"/> when standard output is not a terminal off Windows.</returns>
    public static int? OfStandardOutput()
    {
        if (OperatingSystem.IsWindows())
        {
            return Console.WindowWidth;
        }

        return DescribeWindow(StandardOutput, out WindowSize size) == 0 ? size.Columns : null;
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
