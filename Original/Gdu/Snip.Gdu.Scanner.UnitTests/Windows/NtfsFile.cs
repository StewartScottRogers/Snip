using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>Writes files whose NTFS attributes are set, whatever the directory they are in would give them.</summary>
internal static class NtfsFile
{
    private const uint SetCompression = 0x0009C040;
    private const uint SetSparse = 0x000900C4;

    /// <summary>Writes a file of equal bytes that is compressed or, as told, is not.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="length">The file's length.</param>
    /// <param name="compressed">Whether NTFS compresses the file.</param>
    public static void Write(string path, int length, bool compressed)
    {
        using FileStream file = new(path, FileMode.CreateNew, FileAccess.ReadWrite);
        Control(file.SafeFileHandle, SetCompression, [compressed ? (byte)1 : (byte)0, 0]);
        byte[] content = new byte[length];
        Array.Fill(content, (byte)'a');
        file.Write(content);

        // NTFS compresses only as it writes to the disk; until then the file occupies its whole size.
        file.Flush(flushToDisk: true);
    }

    /// <summary>Makes a sparse file that is not compressed and holds no data.</summary>
    /// <param name="path">The file's path.</param>
    /// <param name="length">The file's length.</param>
    public static void WriteHole(string path, long length)
    {
        using FileStream file = new(path, FileMode.CreateNew, FileAccess.ReadWrite);
        Control(file.SafeFileHandle, SetCompression, [0, 0]);
        Control(file.SafeFileHandle, SetSparse, []);
        file.SetLength(length);
    }

    private static void Control(SafeFileHandle file, uint code, byte[] input)
    {
        if (DeviceIoControl(file, code, input, input.Length, 0, 0, out _, 0) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int DeviceIoControl(
        SafeFileHandle file, uint code, byte[] input, int inputLength, nint output, int outputLength, out int returned, nint overlapped);
}
