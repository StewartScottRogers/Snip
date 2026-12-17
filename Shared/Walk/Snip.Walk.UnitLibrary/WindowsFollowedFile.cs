using System.Runtime.InteropServices;

using Microsoft.Win32.SafeHandles;

namespace Snip.Walk;

/// <summary>Reads a <see cref="FollowedFile"/> on Windows, whose volume serial and file index no System.IO type exposes.</summary>
internal static class WindowsFollowedFile
{
    private const int LongestPlainPath = 247;
    private const uint ShareReadWriteDelete = 7;
    private const uint OpenExisting = 3;
    private const uint BackupSemantics = 0x02000000;

    /// <summary>Opens <paramref name="path"/>, following links, and reads what it is.</summary>
    /// <exception cref="IOException">Windows refuses; <see cref="Exception.HResult"/> holds its error.</exception>
    public static FollowedFile Read(string path)
    {
        // No access is asked for, so a file that cannot be read can still be identified. Directories need BackupSemantics.
        using SafeFileHandle handle = CreateFileW(WithoutLengthLimit(path), 0, ShareReadWriteDelete, 0, OpenExisting, BackupSemantics, 0);
        if (!GetFileInformationByHandle(handle.IsInvalid ? throw LastError(path) : handle, out FileInformation information))
        {
            throw LastError(path);
        }

        ulong number = ((ulong)information.FileIndexHigh << 32) | information.FileIndexLow;
        return new FollowedFile(new FileIdentity(information.VolumeSerialNumber, number), (FileAttributes)information.Attributes);
    }

    /// <summary>The path in the form that Windows does not limit to 260 characters, when it is long enough to need it.</summary>
    internal static string WithoutLengthLimit(string path)
    {
        if (path.Length <= LongestPlainPath || path.StartsWith(@"\\?\", StringComparison.Ordinal))
        {
            return path;
        }

        return path.StartsWith(@"\\", StringComparison.Ordinal) ? @"\\?\UNC\" + path[2..] : @"\\?\" + path;
    }

    private static IOException LastError(string path)
    {
        // Read first: looking up the message replaces the saved error.
        int error = Marshal.GetLastPInvokeError();
        return new IOException($"{Marshal.GetPInvokeErrorMessage(error)} : '{path}'", unchecked((int)0x80070000) | error);
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out FileInformation information);

    /// <summary>Windows' <c>BY_HANDLE_FILE_INFORMATION</c>: thirteen 32-bit fields.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 52)]
    private struct FileInformation
    {
        [FieldOffset(0)]
        public uint Attributes;

        [FieldOffset(28)]
        public uint VolumeSerialNumber;

        [FieldOffset(44)]
        public uint FileIndexHigh;

        [FieldOffset(48)]
        public uint FileIndexLow;
    }
}
