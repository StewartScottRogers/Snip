using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Csvkit.Sqlite.Writing;

/// <summary>Refuses a named pipe on Linux and macOS, where opening one to read waits until another program writes to it.</summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS, where a test covers it; coverage is measured on Windows only.")]
internal static class UnixNamedPipe
{
    // The .NET runtime's own stat wrapper (ADR-0014): FileStatus starts with two 32-bit fields, flags and mode. It is under
    // 200 bytes in every .NET release; the spare room keeps a larger one safe.
    private const int StatusBufferLength = 512;
    private const int ModeOffset = 4;
    private const int FileTypeMask = 0xF000;
    private const int NamedPipe = 0x1000;

    /// <summary>Refuses a path that leads to a named pipe once links are followed. Does nothing on Windows, whose folders hold none.</summary>
    /// <param name="path">The path.</param>
    /// <exception cref="IOException">It is a named pipe.</exception>
    internal static void RequireNone(string path)
    {
        byte[] status = new byte[StatusBufferLength];
        if (!OperatingSystem.IsWindows() && Stat(path, status) == 0
            && (BitConverter.ToInt32(status, ModeOffset) & FileTypeMask) == NamedPipe)
        {
            throw new IOException($"{path} is a named pipe, not a file");
        }
    }

    [DllImport("libSystem.Native", EntryPoint = "SystemNative_Stat")]
    private static extern int Stat([MarshalAs(UnmanagedType.LPUTF8Str)] string path, [Out] byte[] status);
}
