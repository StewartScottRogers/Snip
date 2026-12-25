using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace Snip.Eza.Metadata.UnitTests.Reading;

/// <summary>Makes a Windows directory junction with exactly the target given, which needs no privilege and which .NET cannot do.</summary>
internal static class DirectoryJunction
{
    private const uint GenericWrite = 0x40000000;
    private const uint OpenExisting = 3;
    private const uint BackupSemanticsOnTheLinkItself = 0x02000000 | 0x00200000;
    private const uint SetReparsePoint = 0x000900A4;
    private const uint MountPointTag = 0xA0000003;

    /// <summary>Makes a junction where nothing is yet.</summary>
    /// <param name="path">The junction's absolute path.</param>
    /// <param name="stored">The target as the junction stores it, most often an absolute path after <c>\??\</c>; nothing need be there.</param>
    public static void Create(string path, string stored)
    {
        Directory.CreateDirectory(path);
        byte[] data = ReparseData(Encoding.Unicode.GetBytes(stored));
        using SafeFileHandle junction = CreateFileW(path, GenericWrite, 0, 0, OpenExisting, BackupSemanticsOnTheLinkItself, 0);
        if (junction.IsInvalid || !DeviceIoControl(junction, SetReparsePoint, data, data.Length, 0, 0, out _, 0))
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    // REPARSE_DATA_BUFFER: tag, data length, two offsets and lengths, then the target and an empty name to show, each ending in a null.
    private static byte[] ReparseData(byte[] target)
    {
        const int HeaderLength = 8;
        const int NamesStart = 16;
        byte[] data = new byte[NamesStart + target.Length + 4];
        BinaryPrimitives.WriteUInt32LittleEndian(data, MountPointTag);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(4), (ushort)(data.Length - HeaderLength));
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(10), (ushort)target.Length);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(12), (ushort)(target.Length + 2));
        target.CopyTo(data, NamesStart);
        return data;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, nint security, uint disposition, uint flags, nint template);

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(
        SafeFileHandle file, uint code, byte[] input, int inputLength, nint output, int outputLength, out int returned, nint overlapped);
}
