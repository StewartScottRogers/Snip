using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.TerminalDevices.Unix;

/// <summary>
/// The <c>TIOCGWINSZ</c> request of an open terminal, which fzf makes for the size, for the one thing <c>stty</c> does not
/// say: the height in pixels.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "A real ioctl on a terminal; Snip.TerminalDevices.IntegrationTests make it on a pseudo-terminal.")]
internal static class WindowSizeRequest
{
    private const uint LinuxGetWindowSize = 0x5413;
    private const uint MacOSGetWindowSize = 0x40087468;

    /// <summary>The height in pixels the terminal reports, or 0 when it gives none or the request fails.</summary>
    /// <param name="descriptor">The open terminal's file descriptor.</param>
    public static int ReadPixelHeight(int descriptor)
    {
        WindowSize size = default;
        int result;
        if (!OperatingSystem.IsMacOS())
        {
            result = Ioctl(descriptor, LinuxGetWindowSize, ref size);
        }
        else if (RuntimeInformation.ProcessArchitecture == Architecture.Arm64)
        {
            result = IoctlWithAPointerOnTheStack(descriptor, MacOSGetWindowSize, 0, 0, 0, 0, 0, 0, ref size);
        }
        else
        {
            result = Ioctl(descriptor, MacOSGetWindowSize, ref size);
        }

        return result == 0 ? size.PixelHeight : 0;
    }

    [DllImport("libc", EntryPoint = "ioctl")]
    private static extern int Ioctl(int descriptor, nuint request, ref WindowSize size);

    /// <summary>
    /// <c>ioctl</c> is variadic, and on arm64 macOS a variadic argument is passed on the stack, which .NET cannot ask for.
    /// The six arguments of nothing fill the registers left, so that the pointer goes where <c>ioctl</c> looks for it.
    /// </summary>
    [DllImport("libc", EntryPoint = "ioctl")]
    private static extern int IoctlWithAPointerOnTheStack(int descriptor, nuint request, nint third, nint fourth, nint fifth, nint sixth, nint seventh, nint eighth, ref WindowSize size);

    /// <summary><c>struct winsize</c>.</summary>
    [StructLayout(LayoutKind.Sequential)]
    private struct WindowSize
    {
        public ushort Rows;
        public ushort Columns;
        public ushort PixelWidth;
        public ushort PixelHeight;
    }
}
