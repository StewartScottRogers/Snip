using System.IO.Pipes;
using System.Runtime.Versioning;
using System.Security.AccessControl;
using System.Security.Principal;
using Snip.Csvkit.Sqlite.Writing;
using Snip.SideEffects;

namespace Snip.Csvkit.Sqlite.UnitTests.Writing;

/// <summary>Database files in a temporary directory each test makes and deletes.</summary>
[TestClass]
public sealed class DiskSqliteFileStoreTests
{
    private readonly DiskSqliteFileStore files = new();
    private string directory = string.Empty;

    [TestInitialize]
    public void MakeDirectory() => directory = Directory.CreateTempSubdirectory("snip-sqlite-").FullName;

    [TestCleanup]
    public void DeleteDirectory() => Directory.Delete(directory, recursive: true);

    [TestMethod]
    public void Save_OnDisk_ReplacesTheFileAndLeavesNothingBeside()
    {
        string path = Path.Join(directory, "x.db");
        SqliteDatabaseFile database = SqliteDatabaseFile.Open(path, TimeProvider.System, files);
        database.Session.Execute("CREATE TABLE t(a)");
        database.Save();
        database.Session.Execute("INSERT INTO t VALUES ('é')");
        database.Session.Commit();

        database.Save();

        SqliteDatabaseFile read = SqliteDatabaseFile.Open(path, TimeProvider.System, files);
        Assert.AreEqual("é", read.Session.Execute("SELECT a FROM t").Rows[0][0].Text);
        CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(directory));
    }

    /// <summary>ADR-0213: a refused change leaves the directory as it was.</summary>
    [TestMethod]
    public void EveryChange_WhereSideEffectsAreRefused_IsRefusedAndLeavesNothing()
    {
        string path = Path.Join(directory, "x.db");
        string other = Path.Join(directory, "other.db");
        File.WriteAllText(path, "kept");
        using SideEffectRefusalScope refusing = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.CreateNew(other));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.CopyAccess(path, path));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.Move(path, other, replaceExisting: true));
        Assert.ThrowsExactly<SideEffectRefusedException>(() => files.Delete(path));

        CollectionAssert.AreEqual(new[] { path }, Directory.GetFiles(directory));
        Assert.AreEqual("kept", File.ReadAllText(path));
    }

    [TestMethod]
    public void Save_ThroughASymbolicLink_KeepsTheLink()
    {
        string link = Path.Join(directory, "link.db");
        string target = Path.Join(directory, "target.db");
        File.WriteAllBytes(target, []);
        File.CreateSymbolicLink(link, "target.db");
        SqliteDatabaseFile database = SqliteDatabaseFile.Open(link, TimeProvider.System, files);
        database.Session.Execute("CREATE TABLE t(a)");

        database.Save();

        Assert.IsNotNull(new FileInfo(link).LinkTarget);
        Assert.IsGreaterThan(0, new FileInfo(target).Length);
    }

    [TestMethod]
    public void ResolvePath_NoSuchFile_IsItsFullPath()
    {
        string path = Path.Join(directory, "none.db");

        Assert.AreEqual(path, files.ResolvePath(Path.Join(directory, ".", "none.db")));
        Assert.IsNull(files.OpenRead(path));
        Assert.IsNull(files.OpenToReplace(path));
    }

    /// <summary>The system reads the link's <c>..</c> from the directory the link is in, not from the text of the path (measured with csvkit 2.2.0 on Linux).</summary>
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public void Save_LinkHoldingAParentReferenceBehindALinkToADirectory_ChangesTheFileTheSystemOpens()
    {
        string elsewhere = Path.Join(directory, "far", "deep");
        Directory.CreateDirectory(elsewhere);
        File.CreateSymbolicLink(Path.Join(directory, "link"), "far/deep");
        File.CreateSymbolicLink(Path.Join(elsewhere, "x.db"), "../x.db");
        File.WriteAllBytes(Path.Join(directory, "x.db"), []);
        File.WriteAllBytes(Path.Join(directory, "far", "x.db"), []);
        SqliteDatabaseFile database = SqliteDatabaseFile.Open(Path.Join(directory, "link", "x.db"), TimeProvider.System, files);
        database.Session.Execute("CREATE TABLE t(a)");

        database.Save();

        Assert.AreEqual(0, new FileInfo(Path.Join(directory, "x.db")).Length);
        Assert.IsGreaterThan(0, new FileInfo(Path.Join(directory, "far", "x.db")).Length);
    }

    /// <summary>A pipe and a device have no length to read; the pipe has no writer, and is not waited for.</summary>
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void OpenRead_WindowsNamedPipeOrDevice_Fails()
    {
        string name = "snip-sqlite-" + Guid.NewGuid().ToString("N");
        using NamedPipeServerStream pipe = new(name);

        Assert.EndsWith("is a pipe or a device, not a file", Assert.ThrowsExactly<IOException>(() => files.OpenRead(@"\\.\pipe\" + name)).Message);
        Assert.ThrowsExactly<IOException>(() => files.OpenRead(@"\\.\NUL"));
    }
    [TestMethod]
    public void OpenToReplace_ReadOnlyFile_Fails()
    {
        string path = Path.Join(directory, "x.db");
        File.WriteAllBytes(path, [1]);
        File.SetAttributes(path, FileAttributes.ReadOnly);
        try
        {
            Assert.ThrowsExactly<UnauthorizedAccessException>(() => files.OpenToReplace(path));
        }
        finally
        {
            File.SetAttributes(path, FileAttributes.Normal);
        }
    }

    [TestMethod]
    public void Move_FileAlreadyThere_IsReplacedOnlyWhenAsked()
    {
        string source = Path.Join(directory, "new");
        string target = Path.Join(directory, "old");
        File.WriteAllBytes(source, [1]);
        File.WriteAllBytes(target, [2]);

        Assert.ThrowsExactly<IOException>(() => files.Move(source, target, replaceExisting: false));
        CollectionAssert.AreEqual(new byte[] { 2 }, File.ReadAllBytes(target));

        files.Move(source, target, replaceExisting: true);
        CollectionAssert.AreEqual(new byte[] { 1 }, File.ReadAllBytes(target));
        Assert.IsFalse(File.Exists(source));
    }

    [TestMethod]
    public void CreateNew_FileAlreadyThere_FailsAndKeepsIt()
    {
        string path = Path.Join(directory, "x");
        File.WriteAllBytes(path, [1]);

        Assert.ThrowsExactly<IOException>(() => files.CreateNew(path));

        CollectionAssert.AreEqual(new byte[] { 1 }, File.ReadAllBytes(path));
        files.Delete(path);
        Assert.IsFalse(File.Exists(path));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [SupportedOSPlatform("windows")]
    public void CopyAccess_OnWindows_CopiesTheAccessList()
    {
        string source = Path.Join(directory, "source");
        string target = Path.Join(directory, "target");
        File.WriteAllBytes(source, []);
        File.WriteAllBytes(target, []);
        FileSecurity access = new FileInfo(source).GetAccessControl();
        access.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        access.AddAccessRule(new FileSystemAccessRule(WindowsIdentity.GetCurrent().User!, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(source).SetAccessControl(access);
        Assert.AreNotEqual(AccessOf(source), AccessOf(target));

        files.CopyAccess(source, target);

        Assert.AreEqual(AccessOf(source), AccessOf(target));
    }

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [UnsupportedOSPlatform("windows")]
    public void CopyAccess_OnUnix_CopiesTheMode()
    {
        string source = Path.Join(directory, "source");
        string target = Path.Join(directory, "target");
        File.WriteAllBytes(source, []);
        File.WriteAllBytes(target, []);
        File.SetUnixFileMode(source, UnixFileMode.UserRead | UnixFileMode.UserWrite);
        File.SetUnixFileMode(target, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.OtherRead);

        files.CopyAccess(source, target);

        Assert.AreEqual(File.GetUnixFileMode(source), File.GetUnixFileMode(target));
    }

    [SupportedOSPlatform("windows")]
    private static string AccessOf(string path) =>
        new FileInfo(path).GetAccessControl().GetSecurityDescriptorSddlForm(AccessControlSections.Access);
}
