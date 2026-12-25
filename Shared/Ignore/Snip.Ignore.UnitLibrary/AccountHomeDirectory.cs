using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Ignore;

/// <summary>
/// Finds the home directory the system keeps for the account this process runs as, which ripgrep and fd use when
/// <c>HOME</c>, or on Windows <c>USERPROFILE</c>, is not set or empty (ADR-0383).
/// </summary>
public static class AccountHomeDirectory
{
    // errno's ERANGE, which is the same on Linux and macOS.
    private const int BufferTooSmall = 34;
    private const int LargestBuffer = 1 << 20;

    // Larger than struct passwd on Linux and macOS.
    private const int EntryLength = 256;

    /// <summary>The home directory, or null when the account has none. Whether it exists is not checked.</summary>
    /// <remarks>
    /// <see cref="Environment.GetFolderPath(Environment.SpecialFolder)"/> does for Windows. Elsewhere it answers <c>/</c> for a
    /// user without an entry in the account database, where the upstreams have no home directory.
    /// </remarks>
    [ExcludeFromCodeCoverage(Justification = "One arm per platform; coverage is measured on Windows only.")]
    public static string? Find() => OperatingSystem.IsWindows()
        ? NullWhenEmpty(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))
        : FindOnUnix(GetUserId());

    /// <summary>The home directory of a user on Linux or macOS, or null when the account database has none for it.</summary>
    /// <param name="userId">The user's number.</param>
    [ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
    internal static string? FindOnUnix(uint userId)
    {
        // struct passwd: name, password, two 32-bit IDs, the comment and the directory on Linux; macOS has a time and a class
        // before the comment.
        int directoryOffset = (3 * IntPtr.Size) + (2 * sizeof(uint)) + (OperatingSystem.IsMacOS() ? 2 * IntPtr.Size : 0);
        byte[] entry = new byte[EntryLength];
        for (int length = 1024; length <= LargestBuffer; length *= 2)
        {
            // The entry's texts are in this buffer, so it must stay until they are read.
            nint texts = Marshal.AllocHGlobal(length);
            try
            {
                int error = GetPasswordEntry(userId, entry, texts, (nuint)length, out nint found);
                if (error != BufferTooSmall)
                {
                    return error == 0 && found != 0 ? NullWhenEmpty(Marshal.PtrToStringUTF8(MemoryMarshal.Read<nint>(entry.AsSpan(directoryOffset)))) : null;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(texts);
            }
        }

        return null;
    }

    [ExcludeFromCodeCoverage(Justification = "An account without a home directory cannot be had in a test on Windows.")]
    private static string? NullWhenEmpty(string? directory) => string.IsNullOrEmpty(directory) ? null : directory;

    [DllImport("libc", EntryPoint = "getuid")]
    private static extern uint GetUserId();

    [DllImport("libc", EntryPoint = "getpwuid_r")]
    private static extern int GetPasswordEntry(uint userId, [Out] byte[] entry, nint texts, nuint textsLength, out nint found);
}
