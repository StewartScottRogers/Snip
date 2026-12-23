namespace Snip.Gdu.Scanner.Unix;

/// <summary>The working directory as Go's <c>os.Getwd</c> finds it, measured with gdu 6.0.0 on Linux.</summary>
[TestClass]
public sealed class UnixWorkingDirectoryTests
{
    private static readonly UnixFileStatus Here = new(1, 10, 2, 4096, 8) { Mode = 0x4000 };
    private static readonly UnixFileStatus Elsewhere = new(1, 11, 2, 4096, 8) { Mode = 0x4000 };
    private static readonly UnixFileStatus OnAnotherDevice = new(2, 10, 2, 4096, 8) { Mode = 0x4000 };

    [TestMethod]
    [DataRow("/ln", "/ln", DisplayName = "PWD names it by another path, as through a link")]
    [DataRow("/other", "/real", DisplayName = "PWD is another directory")]
    [DataRow("/device", "/real", DisplayName = "PWD has its inode number on another device")]
    [DataRow("/gone", "/real", DisplayName = "PWD is not there")]
    [DataRow("real", "/real", DisplayName = "PWD is relative")]
    [DataRow("", "/real", DisplayName = "PWD is empty")]
    [DataRow(null, "/real", DisplayName = "PWD is not set")]
    public void Find_EachPwd_IsKeptOnlyWhenItNamesTheWorkingDirectory(string? pwd, string expected)
    {
        FakeUnixFileStatusReader statuses = new FakeUnixFileStatusReader()
            .Add(".", Here).Add("/ln", Here).Add("/other", Elsewhere).Add("/device", OnAnotherDevice);

        Assert.AreEqual(expected, UnixWorkingDirectory.Find(DiskOf(statuses), pwd, () => "/real"));
    }

    [TestMethod]
    public void Find_WorkingDirectoryThatMayNotBeSearched_SaysPermissionDenied()
    {
        AbsolutePathException failure = Assert.ThrowsExactly<AbsolutePathException>(
            () => UnixWorkingDirectory.Find(DiskOf(new FakeUnixFileStatusReader()), "/real", () => "/real"));

        Assert.AreEqual("stat .: permission denied", failure.Message);
    }

    [TestMethod]
    public void Find_DeletedOrRefusedWorkingDirectory_SaysWhatGetwdSays()
    {
        Assert.AreEqual("getwd: no such file or directory", FailureOf(new FileNotFoundException()).Message);
        Assert.AreEqual("getwd: permission denied", FailureOf(new UnauthorizedAccessException()).Message);
    }

    [TestMethod]
    public void GetFullPath_RelativeOrEmpty_IsBelowTheWorkingDirectory()
    {
        SystemScanFileSystem disk = DiskOf(new FakeUnixFileStatusReader().Add(".", Here));
        string here = Path.TrimEndingDirectorySeparator(Directory.GetCurrentDirectory());

        Assert.AreEqual(here, disk.GetFullPath(string.Empty));
        Assert.AreEqual(Path.Join(here, "b"), disk.GetFullPath("a/../b/"));
    }

    private static AbsolutePathException FailureOf(Exception refusal) => Assert.ThrowsExactly<AbsolutePathException>(
        () => UnixWorkingDirectory.Find(DiskOf(new FakeUnixFileStatusReader().Add(".", Here)), "/gone", () => throw refusal));

    private static SystemScanFileSystem DiskOf(FakeUnixFileStatusReader statuses) => new(windows: false, statuses, new FakeUnixDirectoryReader());
}
