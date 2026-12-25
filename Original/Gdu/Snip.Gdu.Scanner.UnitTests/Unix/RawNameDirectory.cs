using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Gdu.Scanner.Unix;

/// <summary>A temporary directory on Linux or macOS that holds names of any bytes, which .NET can neither make nor delete.</summary>
internal sealed class RawNameDirectory : IDisposable
{
    private const int IllegalByteSequenceOnMac = 92;

    private readonly Stack<string> _created = new();

    /// <summary>Gets its absolute path.</summary>
    public string FullPath { get; } = new DirectoryInfo(Directory.CreateTempSubdirectory("snip-gdu-raw-").FullName).FullName;

    /// <summary>Gives the path of an entry in it.</summary>
    public string PathOf(string name) => FullPath + "/" + name;

    /// <summary>Makes a file; the test ends inconclusive on a macOS disk (APFS), which refuses a name that is not UTF-8.</summary>
    public void AddFile(string name, int size) => AddFile(name, new byte[size]);

    /// <inheritdoc cref="AddFile(string, int)"/>
    public void AddFile(string name, byte[] content)
    {
        int descriptor = IsMac ? MacCreate(PathBytes.NullTerminated(PathOf(name)), 0x1A4) : LinuxCreate(PathBytes.NullTerminated(PathOf(name)), 0x1A4);
        EndUnlessMade(descriptor);
        using FileStream file = new(new Microsoft.Win32.SafeHandles.SafeFileHandle(descriptor, ownsHandle: true), FileAccess.Write);
        file.Write(content);
        _created.Push(name);
    }

    /// <summary>Makes a directory.</summary>
    public void AddDirectory(string name)
    {
        byte[] path = PathBytes.NullTerminated(PathOf(name));
        EndUnlessMade(IsMac ? MacMakeDirectory(path, 0x1ED) : LinuxMakeDirectory(path, 0x1ED));
        _created.Push(name);
    }

    /// <summary>Makes a symbolic link.</summary>
    public void AddLink(string name, string text)
    {
        (byte[] target, byte[] path) = (PathBytes.NullTerminated(text), PathBytes.NullTerminated(PathOf(name)));
        EndUnlessMade(IsMac ? MacLink(target, path) : LinuxLink(target, path));
        _created.Push(name);
    }

    /// <summary>Deletes a file, a link or an empty directory, if it is there.</summary>
    public void Remove(string name)
    {
        byte[] path = PathBytes.NullTerminated(PathOf(name));
        _ = IsMac ? MacRemove(path) : LinuxRemove(path);
    }

    public void Dispose()
    {
        while (_created.TryPop(out string? name))
        {
            Remove(name);
        }

        Directory.Delete(FullPath, recursive: true);
    }

    private static bool IsMac => OperatingSystem.IsMacOS();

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
