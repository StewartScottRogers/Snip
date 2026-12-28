using System.Runtime.Versioning;
using Snip.SideEffects;

namespace Snip.Gdu.Tui.Actions.Trash;

/// <summary>The FreeDesktop trash on the real disk of Linux, inside temporary directories only.</summary>
[TestClass]
[OSCondition(OperatingSystems.Linux)]
[SupportedOSPlatform("linux")]
public sealed class UnixTrashFilesTests : IDisposable
{
    private readonly string top = Directory.CreateTempSubdirectory("snip-gdu-trash-").FullName;

    // Another file system than the temporary directory's, where the system has one.
    private readonly string? other = Directory.Exists("/dev/shm") ? $"/dev/shm/snip-gdu-trash-{Guid.NewGuid():N}" : null;

    private string Held => $"{top}/data/Trash/files";

    public void Dispose()
    {
        Directory.Delete(top, recursive: true);
        if (other is not null && Directory.Exists(other))
        {
            Directory.Delete(other, recursive: true);
        }
    }

    [TestMethod]
    public void Move_DirectoryWithLinks_MovesTheLinksAndNeverWhatTheyLeadTo()
    {
        MakeTree();

        TrashResult result = Move(TrashIn($"{top}/data"), $"{top}/in", "in");

        Assert.AreEqual(new TrashResult(true, null), result);
        AssertTreeIn($"{Held}/in");
        StringAssert.Contains(File.ReadAllText($"{top}/data/Trash/info/in.trashinfo"), $"\nPath={top}/in\n");
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode($"{top}/data/Trash/info/in.trashinfo"));
    }

    [TestMethod]
    public void Move_Link_MovesTheLinkItself()
    {
        MakeTree();

        Assert.IsTrue(Move(TrashIn($"{top}/data"), $"{top}/in/dirlink", "dirlink").Moved);

        Assert.AreEqual($"{top}/out", new FileInfo($"{Held}/dirlink").LinkTarget);
        Assert.AreEqual("precious", File.ReadAllText($"{top}/out/precious"));
    }

    [TestMethod]
    public void Move_ToAnotherFileSystem_CopiesAndRemoves()
    {
        if (other is null)
        {
            Assert.Inconclusive("This system has no /dev/shm.");
        }

        MakeTree();
        File.SetUnixFileMode($"{top}/in/sub/deep", UnixFileMode.UserRead);

        TrashResult result = Move(TrashIn(other), $"{top}/in", "in");

        Assert.AreEqual(new TrashResult(true, null), result);
        AssertTreeIn($"{other}/Trash/files/in");
        Assert.AreEqual(UnixFileMode.UserRead, File.GetUnixFileMode($"{other}/Trash/files/in/sub/deep"));
    }

    [TestMethod]
    public void Move_WhereSideEffectsAreRefused_LeavesEverything()
    {
        MakeTree();
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        TrashResult result = Move(TrashIn($"{top}/data"), $"{top}/in", "in");

        Assert.IsFalse(result.Moved);
        Assert.IsFalse(Directory.Exists($"{top}/data"));
        AssertTreeIn($"{top}/in");
    }

    [TestMethod]
    public void Rename_OntoSomethingThere_DoesNotReplaceIt()
    {
        File.WriteAllText($"{top}/from", "new");
        File.WriteAllText($"{top}/to", "old");
        UnixTrashFiles files = new();

        int error = files.Rename($"{top}/from", $"{top}/to");

        Assert.AreEqual("file exists", files.Reason(error));
        Assert.AreEqual("old", File.ReadAllText($"{top}/to"));
    }

    [TestMethod]
    public void Calls_ThatTheSystemRefuses_GiveItsReason()
    {
        UnixTrashFiles files = new();
        string missing = $"{top}/missing/x";
        int[] errors =
        [
            files.Look(missing, out _),
            files.FindDirectory(missing, out _),
            files.MakeDirectory(missing, 448),
            files.CreateFile(missing, []),
            files.Rename(missing, $"{top}/y"),
            files.CopyFile(missing, $"{top}/y", 420),
            files.ListNames(missing, out _),
            files.Remove(missing, isDirectory: false),
            files.Remove(missing, isDirectory: true),
        ];

        foreach (int error in errors)
        {
            Assert.AreEqual("no such file or directory", files.Reason(error));
        }
    }

    private static FreeDesktopTrash TrashIn(string data) =>
        new(new UnixTrashFiles(), name => name == "XDG_DATA_HOME" ? data : null, TimeProvider.System);

    private static TrashResult Move(FreeDesktopTrash trash, string path, string name) => trash.Move(path, name);

    private void MakeTree()
    {
        Directory.CreateDirectory($"{top}/in/sub");
        Directory.CreateDirectory($"{top}/out");
        File.WriteAllText($"{top}/in/a b$(x)'%", "bytes");
        File.WriteAllText($"{top}/in/sub/deep", "deep");
        File.WriteAllText($"{top}/out/precious", "precious");
        File.CreateSymbolicLink($"{top}/in/filelink", $"{top}/out/precious");
        Directory.CreateSymbolicLink($"{top}/in/dirlink", $"{top}/out");
        File.CreateSymbolicLink($"{top}/in/dangling", "nowhere");
    }

    private void AssertTreeIn(string directory)
    {
        Assert.AreEqual("bytes", File.ReadAllText($"{directory}/a b$(x)'%"));
        Assert.AreEqual($"{top}/out/precious", new FileInfo($"{directory}/filelink").LinkTarget);
        Assert.AreEqual($"{top}/out", new FileInfo($"{directory}/dirlink").LinkTarget);
        Assert.AreEqual("nowhere", new FileInfo($"{directory}/dangling").LinkTarget);
        Assert.AreEqual("precious", File.ReadAllText($"{top}/out/precious"));
        if (directory != $"{top}/in")
        {
            Assert.IsFalse(Directory.Exists($"{top}/in"));
        }
    }
}
