using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Snip.Gdu.Scanner.Windows;

/// <summary>Makes a Windows directory junction, as <c>mklink /J</c> does, without a child process; .NET itself makes only symbolic links.</summary>
internal static class DirectoryJunction
{
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint BackupSemanticsOnTheLinkItself = 0x02000000 | 0x00200000;
    private const uint SetReparsePoint = 0x000900A4;
    private const uint MountPointTag = 0xA0000003;

    /// <summary>Makes a junction where nothing is yet.</summary>
    /// <param name="path">The junction's absolute path.</param>
    /// <param name="target">The absolute path it leads to, which need not exist; <c>\\?\Volume{...}\</c> paths make a mounted volume.</param>
    public static void Create(string path, string target)
    {
        Directory.CreateDirectory(path);
        byte[] data = ReparseData(target);
        using SafeFileHandle junction = CreateFileW(path, GenericWrite, 0, 0, OpenExisting, BackupSemanticsOnTheLinkItself, 0);
        if (junction.IsInvalid || DeviceIoControl(junction, SetReparsePoint, data, data.Length, 0, 0, out _, 0) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>The path in its <c>\\?\Volume{...}\</c> form, which a mounted volume holds.</summary>
    /// <param name="path">An absolute path on a local drive.</param>
    public static string OnItsVolume(string path)
    {
        string drive = Path.GetPathRoot(path)!;
        char[] name = new char[64];
        if (GetVolumeNameForVolumeMountPointW(drive, name, name.Length) == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        return new string(name, 0, Array.IndexOf(name, '\0')) + path[drive.Length..];
    }

    /// <summary>Deletes a directory and all in it, but of a junction only the junction, which .NET's recursive delete fails on.</summary>
    /// <param name="directory">The directory's path.</param>
    public static void DeleteTree(string directory)
    {
        foreach (DirectoryInfo child in new DirectoryInfo(directory).EnumerateDirectories())
        {
            if (child.Attributes.HasFlag(FileAttributes.ReparsePoint))
            {
                child.Delete();
            }
            else
            {
                DeleteTree(child.FullName);
            }
        }

        Directory.Delete(directory, recursive: true);
    }

    // REPARSE_DATA_BUFFER: tag, data length, four name offsets and lengths, then both names, each ending in a null.
    private static byte[] ReparseData(string target)
    {
        const int HeaderLength = 8;
        const int NamesStart = 16;
        string plainTarget = target.StartsWith(@"\\?\", StringComparison.Ordinal) ? target[4..] : target;
        byte[] substitute = Encoding.Unicode.GetBytes(@"\??\" + plainTarget);
        byte[] print = Encoding.Unicode.GetBytes(target);
        byte[] data = new byte[NamesStart + substitute.Length + 2 + print.Length + 2];
        BinaryPrimitives.WriteUInt32LittleEndian(data, MountPointTag);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(4), (ushort)(data.Length - HeaderLength));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(10), (ushort)substitute.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(12), (ushort)(substitute.Length + 2));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(14), (ushort)print.Length);
        substitute.CopyTo(data, NamesStart);
        print.CopyTo(data, NamesStart + substitute.Length + 2);
        return data;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern int DeviceIoControl(
        SafeFileHandle file, uint code, byte[] input, int inputLength, nint output, int outputLength, out int returned, nint overlapped);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern int GetVolumeNameForVolumeMountPointW(string mountPoint, [Out] char[] volumeName, int length);
}
