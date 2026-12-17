namespace Snip.Gdu.Scanner;

[TestClass]
public sealed class GoErrorTextTests
{
    private static readonly ScanEntry Folder = new("p", "/p", ScanEntryKind.Directory, 0, 0, default);
    private static readonly ScanEntry File = new("p", "/p", ScanEntryKind.RegularFile, 0, 0, default);

    [TestMethod]
    public void MissingRoot_EachPlatformAndParent_GivesGosText()
    {
        Assert.AreEqual("GetFileAttributesEx /p/x: The system cannot find the file specified.", GoErrorText.MissingRoot("/p/x", Folder, windows: true));
        Assert.AreEqual("GetFileAttributesEx /p/x: The system cannot find the path specified.", GoErrorText.MissingRoot("/p/x", File, windows: true));
        Assert.AreEqual("GetFileAttributesEx /p/x: The system cannot find the path specified.", GoErrorText.MissingRoot("/p/x", null, windows: true));
        Assert.AreEqual("stat /p/x: no such file or directory", GoErrorText.MissingRoot("/p/x", Folder, windows: false));
        Assert.AreEqual("stat /p/x: no such file or directory", GoErrorText.MissingRoot("/p/x", null, windows: false));
        Assert.AreEqual("stat /p/x: not a directory", GoErrorText.MissingRoot("/p/x", File, windows: false));
    }

    [TestMethod]
    public void DirectoryReadFailure_EachCauseAndPlatform_GivesGosText()
    {
        IOException io = new();
        UnauthorizedAccessException denied = new();

        Assert.AreEqual("The system cannot find the path specified.", GoErrorText.DirectoryReadFailure(io, "/p", isFile: true, windows: true));
        Assert.AreEqual("readdirent /p: not a directory", GoErrorText.DirectoryReadFailure(io, "/p", isFile: true, windows: false));
        Assert.AreEqual("open /p: Access is denied.", GoErrorText.DirectoryReadFailure(denied, "/p", isFile: false, windows: true));
        Assert.AreEqual("open /p: permission denied", GoErrorText.DirectoryReadFailure(denied, "/p", isFile: false, windows: false));
        Assert.AreEqual("open /p: The system cannot find the file specified.", GoErrorText.DirectoryReadFailure(io, "/p", isFile: false, windows: true));
        Assert.AreEqual("open /p: no such file or directory", GoErrorText.DirectoryReadFailure(io, "/p", isFile: false, windows: false));
    }
}
