using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Fd.Filters;

/// <summary>
/// Looks names up in the Linux or macOS account database through the C library's <c>getpwnam</c>
/// and <c>getgrnam</c>, as fd does (ADR-0019). Both platforms put <c>pw_uid</c> and <c>gr_gid</c>
/// after two pointers, as 32-bit ids. Not for Windows, where fd has no <c>--owner</c>.
/// </summary>
// Not measured: coverage is measured on Windows only, where the C library cannot be loaded.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
public sealed class UnixAccountLookup : IAccountLookup
{
    /// <inheritdoc/>
    public bool TryGetUserId(string name, out uint userId) => TryReadId(GetPasswordEntry(name), out userId);

    /// <inheritdoc/>
    public bool TryGetGroupId(string name, out uint groupId) => TryReadId(GetGroupEntry(name), out groupId);

    // pw_uid follows pw_name and pw_passwd; gr_gid follows gr_name and gr_passwd.
    private static bool TryReadId(IntPtr entry, out uint id)
    {
        id = entry == IntPtr.Zero ? 0 : unchecked((uint)Marshal.ReadInt32(entry, 2 * IntPtr.Size));
        return entry != IntPtr.Zero;
    }

    [DllImport("libc", EntryPoint = "getpwnam")]
    private static extern IntPtr GetPasswordEntry([MarshalAs(UnmanagedType.LPUTF8Str)] string name);

    [DllImport("libc", EntryPoint = "getgrnam")]
    private static extern IntPtr GetGroupEntry([MarshalAs(UnmanagedType.LPUTF8Str)] string name);
}
