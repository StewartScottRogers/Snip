using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Csvkit.Arguments.Input;

/// <summary>
/// Python's <c>os.path.exists</c>. Off Windows it asks the system about the path as given, because .NET takes <c>x/..</c> out of the
/// text first and would answer for another file where <c>x</c> is a link, a file or missing (ADR-0308).
/// </summary>
public static class PythonPathExistence
{
    // The .NET runtime's own stat wrapper (ADR-0014) fills in a FileStatus, which is under 200 bytes in every .NET release;
    // the spare room keeps a larger one safe.
    private const int StatusBufferLength = 512;

    private static readonly Func<string, bool> ExistsHere = SelectForThisPlatform();

    /// <summary>Whether the path leads to a file or directory. On Windows a link to nothing counts too, as for <see cref="Path.Exists"/>.</summary>
    /// <param name="path">The path; one holding NUL does not exist.</param>
    /// <returns>Whether it exists.</returns>
    public static bool Exists(string path)
    {
        ArgumentNullException.ThrowIfNull(path);
        return ExistsHere(path);
    }

    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where tests cover it; coverage is measured on Windows only.")]
    private static bool ExistsToTheSystem(string path) => !path.Contains('\0') && Stat(path, new byte[StatusBufferLength]) == 0;

    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    private static Func<string, bool> SelectForThisPlatform() => OperatingSystem.IsWindows() ? Path.Exists : ExistsToTheSystem;

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);
}
