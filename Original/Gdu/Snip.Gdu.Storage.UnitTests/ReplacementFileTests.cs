using System.Runtime.Versioning;
using Snip.Gdu.Scanner;
using Snip.SideEffects;

namespace Snip.Gdu.Storage;

[TestClass]
public sealed class ReplacementFileTests : IDisposable
{
    private readonly string _directory = Directory.CreateTempSubdirectory("snip-gdu-replacement-").FullName;
    private readonly AlteredScanFileSystem _files = new();

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private string Target => Path.Join(_directory, "target");

    private string Beside => Path.Join(_directory, "beside");

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void MoveOver_FileOrNothing_GivesThePathTheNewContent(bool isThere)
    {
        if (isThere)
        {
            File.WriteAllText(Target, "old");
        }

        Assert.IsNull(WriteAndMove(_ => null));

        AssertHolds(Target, "new");
    }

    [TestMethod]
    public void MoveOver_Refused_LeavesWhatIsThereAndRemovesTheNewFile()
    {
        File.WriteAllText(Target, "old");

        Assert.AreEqual("3 bytes", WriteAndMove(entry => $"{entry!.ApparentSize} bytes"));

        AssertHolds(Target, "old");
    }

    // What is put there between the look, which found nothing, and the renaming.
    [TestMethod]
    public void MoveOver_FileThatAppearsAfterTheLook_IsKept()
    {
        Assert.ThrowsExactly<IOException>(() => WriteAndMove(entry =>
        {
            Assert.IsNull(entry);
            File.WriteAllText(Target, "theirs");
            return null;
        }));

        AssertHolds(Target, "theirs");
    }

    [TestMethod]
    public void Create_NameTaken_ThrowsAndLeavesTheFile()
    {
        File.WriteAllText(Beside, "theirs");

        Assert.ThrowsExactly<IOException>(() => ReplacementFile.Create(Beside, isForOwnerAlone: true));

        AssertHolds(Beside, "theirs");
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("target")]
    [DataRow("nowhere")]
    public void Create_LinkAtTheName_IsNotFollowed(string leadsTo)
    {
        File.WriteAllText(Target, "old");
        File.CreateSymbolicLink(Beside, leadsTo);

        Assert.ThrowsExactly<IOException>(() => ReplacementFile.Create(Beside, isForOwnerAlone: true));

        Assert.AreEqual(leadsTo, new FileInfo(Beside).LinkTarget);
        Assert.AreEqual("old", File.ReadAllText(Target));
        Assert.HasCount(2, Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void CopyPermissionsFrom_File_GivesItsReadWriteAndExecuteRightsAlone()
    {
        const UnixFileMode Rights = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupExecute | UnixFileMode.OtherRead;
        File.WriteAllText(Target, "old");
        File.SetUnixFileMode(Target, Rights | UnixFileMode.SetUser);
        using ReplacementFile file = ReplacementFile.Create(Beside, isForOwnerAlone: true);
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Beside));

        file.CopyPermissionsFrom(Path.Join(_directory, "none"));
        Assert.AreEqual(UnixFileMode.UserRead | UnixFileMode.UserWrite, File.GetUnixFileMode(Beside));
        file.CopyPermissionsFrom(Target);

        Assert.AreEqual(Rights, File.GetUnixFileMode(Beside));
    }

    [TestMethod]
    public void Dispose_ContentStillHeldInMemory_RemovesTheFile()
    {
        using (ReplacementFile file = ReplacementFile.Create(Beside, isForOwnerAlone: false))
        {
            Assert.AreEqual(Beside, file.Path);
            file.Content.WriteByte(1);
        }

        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
    }

    [TestMethod]
    public void Dispose_DirectoryGone_ThrowsNothing()
    {
        ReplacementFile file = ReplacementFile.Create(Beside, isForOwnerAlone: false);
        file.FinishContent();
        Directory.Delete(_directory, recursive: true);

        file.Dispose();

        Assert.IsFalse(Directory.Exists(_directory));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void MoveOver_DatabaseHeldOpenOnWindows_ThrowsAndLeavesIt()
    {
        File.WriteAllText(Target, "old");
        ScanDatabase database = new(Target, windows: true, '\\');
        using (IDisposable? held = database.HoldOpen())
        {
            Assert.IsNotNull(held);
            Assert.ThrowsExactly<UnauthorizedAccessException>(() => WriteAndMove(_ => null));
        }

        AssertHolds(Target, "old");
    }

    [TestMethod]
    public void HoldOpen_NoDatabase_IsNull() => Assert.IsNull(new ScanDatabase(Target, windows: false, '/').HoldOpen());

    [TestMethod]
    public void Create_SideEffectsRefused_LeavesNothing()
    {
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => ReplacementFile.Create(Beside, isForOwnerAlone: true));

        Assert.IsEmpty(Directory.GetFileSystemEntries(_directory));
    }

    private string? WriteAndMove(Func<ScanEntry?, string?> findRefusal)
    {
        using ReplacementFile file = ReplacementFile.Create(Beside, isForOwnerAlone: true);
        file.Content.Write("new"u8);
        file.FinishContent();
        return file.MoveOver(Target, _files, findRefusal);
    }

    private void AssertHolds(string path, string content)
    {
        Assert.AreEqual(path, Directory.GetFileSystemEntries(_directory).Single());
        Assert.AreEqual(content, File.ReadAllText(path));
    }
}
