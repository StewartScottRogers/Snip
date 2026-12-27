using System.Runtime.InteropServices;
using Snip.UnixPaths;

namespace Snip.Api;

/// <summary>
/// Makes <c>bad</c> + the byte FF, a folder whose name is not UTF-8, the process's working folder on Linux, beside <c>bad</c> + U+FFFD,
/// the folder .NET takes it for. Each holds a file <c>f</c>. The working folder is the whole process's, so a test that makes one must not
/// run beside another test. Also compiled into Snip.Mcp.UnitTests.
/// </summary>
internal sealed class UnreadableWorkingFolder : IDisposable
{
    /// <summary>What <c>f</c> in the working folder holds.</summary>
    public const string Mine = "{\"folder\": \"mine\"}\n";

    /// <summary>What <c>f</c> in the folder beside it holds.</summary>
    public const string Beside = "{\"folder\": \"beside\"}\n";

    private const int OwnerMayDoAll = 448;

    private readonly string _previous = Directory.GetCurrentDirectory();
    private readonly string _root = Directory.CreateTempSubdirectory("snip-unreadable-folder-").FullName;
    private readonly string _folder;

    public UnreadableWorkingFolder()
    {
        _folder = _root + "/bad\uDCFF";
        Succeed(MakeDirectory(PathBytes.NullTerminated(_folder), OwnerMayDoAll));
        Directory.CreateDirectory(BesideFolder);
        File.WriteAllText(BesideFile, Beside);
        Succeed(ChangeDirectory(PathBytes.NullTerminated(_folder)));
        File.WriteAllText(MineFileByTheTemporaryName, Mine);
        Succeed(Rename(PathBytes.NullTerminated(MineFileByTheTemporaryName), PathBytes.NullTerminated(_folder + "/f")));
    }

    /// <summary>Gets what <c>f</c> in the folder beside the working folder holds now.</summary>
    public string BesideText => File.ReadAllText(BesideFile);

    /// <summary>Gets what <c>f</c> in the working folder holds now.</summary>
    public string MineText => System.Text.Encoding.UTF8.GetString(ReadMine());

    // U+FFFD is a letter a name can hold, so .NET makes and reads this folder as it is.
    private string BesideFolder => _root + "/bad\uFFFD";

    private string BesideFile => BesideFolder + "/f";

    private string MineFileByTheTemporaryName => _root + "/mine";

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_previous);

        // .NET cannot name the folder or what is in it, so each is removed by its bytes.
        foreach (UnixEntryName entry in UnixFiles.NamesIn(_folder))
        {
            Succeed(Unlink(PathBytes.NullTerminated($"{_folder}/{entry.Name}")));
        }

        Succeed(RemoveDirectory(PathBytes.NullTerminated(_folder)));
        Directory.Delete(_root, recursive: true);
    }

    private byte[] ReadMine()
    {
        using FileStream file = UnixFiles.OpenFile(_folder + "/f");
        using MemoryStream bytes = new();
        file.CopyTo(bytes);
        return bytes.ToArray();
    }

    private static void Succeed(int result) => Assert.AreEqual(0, result, $"errno {Marshal.GetLastPInvokeError()}");

    [DllImport("libc", EntryPoint = "mkdir", SetLastError = true)]
    private static extern int MakeDirectory(byte[] path, int mode);

    [DllImport("libc", EntryPoint = "chdir", SetLastError = true)]
    private static extern int ChangeDirectory(byte[] path);

    [DllImport("libc", EntryPoint = "rename", SetLastError = true)]
    private static extern int Rename(byte[] from, byte[] to);

    [DllImport("libc", EntryPoint = "unlink", SetLastError = true)]
    private static extern int Unlink(byte[] path);

    [DllImport("libc", EntryPoint = "rmdir", SetLastError = true)]
    private static extern int RemoveDirectory(byte[] path);
}
