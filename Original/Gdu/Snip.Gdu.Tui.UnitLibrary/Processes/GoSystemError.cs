using System.Runtime.InteropServices;

namespace Snip.Gdu.Tui.Processes;

/// <summary>Go's words for the operating system's errors.</summary>
internal static class GoSystemError
{
    /// <summary>The text of an error number: the system's own, which Go has in lower case off Windows.</summary>
    /// <param name="number">The number.</param>
    public static string Text(int number) => InGosCase(Marshal.GetPInvokeErrorMessage(number), OperatingSystem.IsWindows());

    /// <summary>Gives the system's text the case Go has it in.</summary>
    /// <param name="text">The system's text.</param>
    /// <param name="isWindows">Whether it is Windows's.</param>
    internal static string InGosCase(string text, bool isWindows) => isWindows ? text : char.ToLowerInvariant(text[0]) + text[1..];
}
