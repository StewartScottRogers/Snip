using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Names users and groups through the C library's <c>getpwuid</c> and <c>getgrgid</c>. Both <c>struct passwd</c> and
/// <c>struct group</c> start with a pointer to the name on Linux and macOS.
/// </summary>
// Not measured: coverage is measured on Windows only, where the C library cannot be loaded.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal sealed class UnixAccountNames : IAccountNames
{
    /// <inheritdoc/>
    public string? UserName(uint userId) => ReadName(GetPasswordEntry(userId));

    /// <inheritdoc/>
    public string? GroupName(uint groupId) => ReadName(GetGroupEntry(groupId));

    private static string? ReadName(IntPtr entry) =>
        entry == IntPtr.Zero ? null : Marshal.PtrToStringUTF8(Marshal.ReadIntPtr(entry));

    [DllImport("libc", EntryPoint = "getpwuid")]
    private static extern IntPtr GetPasswordEntry(uint userId);

    [DllImport("libc", EntryPoint = "getgrgid")]
    private static extern IntPtr GetGroupEntry(uint groupId);
}
