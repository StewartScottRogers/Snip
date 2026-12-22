using System.Runtime.InteropServices;

namespace Snip.Fzf.Source.Walking;

/// <summary>Tells a Windows junction from a symbolic link by its reparse tag, which no System.IO type exposes.</summary>
internal static class WindowsJunction
{
    private const uint MountPointTag = 0xA0000003;
    private const nint InvalidHandle = -1;

    /// <summary>Whether a junction is at <paramref name="path"/>; a path that cannot be looked up is not one.</summary>
    public static bool IsAt(string path)
    {
        nint search = FindFirstFileW(WithoutLengthLimit(path), out FoundFile found);
        if (search == InvalidHandle)
        {
            return false;
        }

        FindClose(search);
        return IsJunction((FileAttributes)found.Attributes, found.ReparseTag);
    }

    /// <summary>Whether an entry is a junction. The tag means nothing unless the entry is a reparse point.</summary>
    internal static bool IsJunction(FileAttributes attributes, uint reparseTag) =>
        attributes.HasFlag(FileAttributes.ReparsePoint) && reparseTag == MountPointTag;

    /// <summary>The full path in the form that Windows does not limit to 260 characters.</summary>
    internal static string WithoutLengthLimit(string path)
    {
        if (path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern nint FindFirstFileW(string path, out FoundFile found);

    [DllImport("kernel32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FindClose(nint search);

    /// <summary>Windows' <c>WIN32_FIND_DATAW</c>, whose <c>dwReserved0</c> is the reparse tag.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 592)]
    private struct FoundFile
    {
        [FieldOffset(0)]
        public uint Attributes;

        [FieldOffset(36)]
        public uint ReparseTag;
    }
}
