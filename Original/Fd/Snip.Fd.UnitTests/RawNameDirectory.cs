using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Snip.UnixPaths;

namespace Snip.Fd;

/// <summary>A temporary directory on Linux or macOS that holds names of any bytes, which .NET can neither make nor delete. Each name is text as <see cref="PathBytes"/> reads it.</summary>
internal sealed class RawNameDirectory : IDisposable
{
    private const int IllegalByteSequenceOnMac = 92;
    private const int OwnerMayWriteAllMayRead = 0x1A4;
    private const int OwnerMayWriteAllMayExecute = 0x1ED;

    private readonly Stack<string> created = new();

    /// <summary>Gets its absolute path.</summary>
    public string FullPath { get; } = Directory.CreateTempSubdirectory("snip-fd-raw-").FullName;

    /// <summary>Makes a file; the test ends inconclusive on a macOS disk (APFS), which refuses a name that is not UTF-8.</summary>
    public RawNameDirectory AddFile(string name, string content = "", bool isExecutable = false)
    {
        int mode = isExecutable ? OwnerMayWriteAllMayExecute : OwnerMayWriteAllMayRead;
        int descriptor = IsMac ? MacCreate(BytesOf(name), (ushort)mode) : LinuxCreate(BytesOf(name), (uint)mode);
        EndUnlessMade(descriptor);
        using FileStream file = new(new SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Write);
        file.Write(PathBytes.Of(content));
        created.Push(name);
        return this;
    }

    /// <summary>Makes a directory.</summary>
    public RawNameDirectory AddDirectory(string name)
    {
        EndUnlessMade(IsMac ? MacMakeDirectory(BytesOf(name), OwnerMayWriteAllMayExecute) : LinuxMakeDirectory(BytesOf(name), OwnerMayWriteAllMayExecute));
        created.Push(name);
        return this;
    }

    /// <summary>Makes a symbolic link.</summary>
    public RawNameDirectory AddLink(string name, string text)
    {
        byte[] target = PathBytes.NullTerminated(text);
        EndUnlessMade(IsMac ? MacLink(target, BytesOf(name)) : LinuxLink(target, BytesOf(name)));
        created.Push(name);
        return this;
    }

    public void Dispose()
    {
        while (created.TryPop(out string? name))
        {
            _ = IsMac ? MacRemove(BytesOf(name)) : LinuxRemove(BytesOf(name));
        }

        Directory.Delete(FullPath);
    }

    private static bool IsMac => OperatingSystem.IsMacOS();

    private byte[] BytesOf(string name) => PathBytes.NullTerminated(FullPath + "/" + name);

    private static void EndUnlessMade(int result)
    {
        int error = result < 0 ? Marshal.GetLastPInvokeError() : 0;
        if (IsMac && error == IllegalByteSequenceOnMac)
        {
            Assert.Inconclusive("This macOS disk refuses a name that is not UTF-8, so it cannot hold one.");
        }

        Assert.AreEqual(0, error, Marshal.GetPInvokeErrorMessage(error));
    }

    [DllImport("libc.so.6", EntryPoint = "creat", SetLastError = true)]
    private static extern int LinuxCreate(byte[] path, uint mode);

    [DllImport("libc.so.6", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int LinuxMakeDirectory(byte[] path, uint mode);

    [DllImport("libc.so.6", EntryPoint = "symlink", SetLastError = true)]
    private static extern int LinuxLink(byte[] target, byte[] path);

    [DllImport("libc.so.6", EntryPoint = "remove")]
    private static extern int LinuxRemove(byte[] path);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "creat", SetLastError = true)]
    private static extern int MacCreate(byte[] path, ushort mode);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int MacMakeDirectory(byte[] path, ushort mode);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "symlink", SetLastError = true)]
    private static extern int MacLink(byte[] target, byte[] path);

    [DllImport("/usr/lib/libSystem.B.dylib", EntryPoint = "remove")]
    private static extern int MacRemove(byte[] path);
}
