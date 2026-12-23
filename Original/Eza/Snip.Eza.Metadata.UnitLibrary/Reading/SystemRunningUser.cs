using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads the <see cref="RunningUser"/> through the C library's <c>getuid</c>, <c>getpwuid</c> and <c>getgrouplist</c>; on
/// Windows, where eza has no user or group column, it is unknown.
/// </summary>
// Not measured: coverage is measured on Windows only, where the C library cannot be loaded.
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
public static class SystemRunningUser
{
    private const int MostGroups = 65_536;

    /// <summary>Reads the running user.</summary>
    /// <returns>The user, or <see cref="RunningUser.Unknown"/> on Windows.</returns>
    public static RunningUser Read()
    {
        if (OperatingSystem.IsWindows())
        {
            return RunningUser.Unknown;
        }

        uint user = GetUserId();
        IntPtr account = GetPasswordEntry(user);
        return new RunningUser(user, account == IntPtr.Zero ? [] : GroupsOf(account));
    }

    // struct passwd starts with the name, the password, the user ID and the primary group ID on Linux and macOS.
    private static long[] GroupsOf(IntPtr account)
    {
        IntPtr name = Marshal.ReadIntPtr(account);
        uint primary = unchecked((uint)Marshal.ReadInt32(account, (2 * IntPtr.Size) + sizeof(uint)));
        for (int capacity = 64; capacity <= MostGroups; capacity *= 2)
        {
            uint[] groups = new uint[capacity];
            int count = capacity;
            if (GetGroupList(name, primary, groups, ref count) >= 0)
            {
                return [.. groups.Take(count).Select(group => (long)group)];
            }
        }

        return [primary];
    }

    [DllImport("libc", EntryPoint = "getuid")]
    private static extern uint GetUserId();

    [DllImport("libc", EntryPoint = "getpwuid")]
    private static extern IntPtr GetPasswordEntry(uint userId);

    [DllImport("libc", EntryPoint = "getgrouplist")]
    private static extern int GetGroupList(IntPtr user, uint group, [Out] uint[] groups, ref int count);
}
