using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using Snip.UnixPaths;

namespace Snip.Eza.Metadata.Reading;

/// <summary>
/// Reads extended attributes through the C library: <c>llistxattr</c> and <c>lgetxattr</c> on Linux (<c>listxattr</c> and
/// <c>getxattr</c> to follow a link), and on macOS <c>listxattr</c> and <c>getxattr</c> with a flag not to follow one.
/// </summary>
[ExcludeFromCodeCoverage(Justification = "Runs only on Linux and macOS; coverage is measured on Windows only.")]
internal static class UnixExtendedAttributes
{
    private const int DoNotFollowOnMacOs = 1;

    private delegate nint ReadBytes(byte[]? buffer, nuint length);

    /// <summary>Reads the attributes.</summary>
    /// <param name="path">The entry's path.</param>
    /// <param name="followLink">Whether a final symbolic link is followed.</param>
    /// <returns>The attributes in the system's order; none when one cannot be read.</returns>
    public static IReadOnlyList<ExtendedAttribute> Read(string path, bool followLink)
    {
        byte[] bytes = PathBytes.NullTerminated(path);
        if (ReadAll((buffer, length) => List(bytes, buffer, length, followLink)) is not { } names)
        {
            return [];
        }

        List<ExtendedAttribute> attributes = [];
        foreach (string name in Encoding.UTF8.GetString(names).Split('\0', StringSplitOptions.RemoveEmptyEntries))
        {
            if (ReadAll((buffer, length) => Get(bytes, name, buffer, length, followLink)) is not { } value)
            {
                return [];
            }

            attributes.Add(new ExtendedAttribute(name, value));
        }

        return attributes;
    }

    // Asked with no buffer, each call gives the length it needs.
    private static byte[]? ReadAll(ReadBytes read)
    {
        nint length = read(null, 0);
        if (length <= 0)
        {
            return length == 0 ? [] : null;
        }

        byte[] buffer = new byte[length];
        nint filled = read(buffer, (nuint)length);
        return filled < 0 ? null : buffer[..(int)filled];
    }

    private static nint List(byte[] path, byte[]? buffer, nuint length, bool followLink)
    {
        if (OperatingSystem.IsMacOS())
        {
            return MacList(path, buffer, length, followLink ? 0 : DoNotFollowOnMacOs);
        }

        return followLink ? LinuxListTarget(path, buffer, length) : LinuxList(path, buffer, length);
    }

    private static nint Get(byte[] path, string name, byte[]? buffer, nuint length, bool followLink)
    {
        if (OperatingSystem.IsMacOS())
        {
            return MacGet(path, name, buffer, length, 0, followLink ? 0 : DoNotFollowOnMacOs);
        }

        return followLink ? LinuxGetTarget(path, name, buffer, length) : LinuxGet(path, name, buffer, length);
    }

    [DllImport("libc", EntryPoint = "llistxattr")]
    private static extern nint LinuxList(byte[] path, [Out] byte[]? list, nuint size);

    [DllImport("libc", EntryPoint = "listxattr")]
    private static extern nint LinuxListTarget(byte[] path, [Out] byte[]? list, nuint size);

    [DllImport("libc", EntryPoint = "lgetxattr")]
    private static extern nint LinuxGet(byte[] path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [Out] byte[]? value, nuint size);

    [DllImport("libc", EntryPoint = "getxattr")]
    private static extern nint LinuxGetTarget(byte[] path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [Out] byte[]? value, nuint size);

    [DllImport("libc", EntryPoint = "listxattr")]
    private static extern nint MacList(byte[] path, [Out] byte[]? list, nuint size, int options);

    [DllImport("libc", EntryPoint = "getxattr")]
    private static extern nint MacGet(byte[] path, [MarshalAs(UnmanagedType.LPUTF8Str)] string name, [Out] byte[]? value, nuint size, uint position, int options);
}
