using System.Runtime.InteropServices;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>
/// Makes a path absolute as Go's <c>filepath.Abs</c> does on Windows: with <c>GetFullPathNameW</c> alone, which keeps an 8.3 short name
/// (ADR-0389). .NET's <see cref="Path.GetFullPath(string)"/> turns one into the long name, in the working directory too.
/// </summary>
internal static class WindowsFullPath
{
    /// <summary>The words of Windows for a path it cannot make absolute.</summary>
    public const string NoPathSyntax = "The filename, directory name, or volume label syntax is incorrect.";

    private const string TooLong = "The filename or extension is too long.";
    private const int NameTooLong = 206;
    private const int UsualLength = 260;

    /// <summary>Gives the absolute path, clean but for a separator at its end.</summary>
    /// <param name="path">The path, not empty and without a NUL; one in the <c>\\?\</c> form is taken as it is, as by .NET.</param>
    /// <returns>The path, whether or not anything is there.</returns>
    /// <exception cref="AbsolutePathException">Windows refuses the path.</exception>
    public static string Of(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        char[] found = new char[UsualLength];
        uint length = GetFullPathNameW(path, (uint)found.Length, found, 0);
        while (length > found.Length)
        {
            // The length it needs, with the NUL at the end.
            found = new char[length];
            length = GetFullPathNameW(path, length, found, 0);
        }

        return length > 0 ? new string(found, 0, (int)length) : throw new AbsolutePathException(ReasonOf(Marshal.GetLastPInvokeError()));
    }

    private static string ReasonOf(int error) => error == NameTooLong ? TooLong : NoPathSyntax;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetFullPathNameW(string path, uint length, [Out] char[] found, nint namePart);
}
