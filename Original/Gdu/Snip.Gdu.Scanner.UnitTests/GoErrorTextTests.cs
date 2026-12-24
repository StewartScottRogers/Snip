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

        Assert.AreEqual("The system cannot find the path specified.", GoErrorText.DirectoryReadFailure(io, isFile: true, windows: true));
        Assert.AreEqual("not a directory", GoErrorText.DirectoryReadFailure(io, isFile: true, windows: false));
        Assert.AreEqual("Access is denied.", GoErrorText.DirectoryReadFailure(denied, isFile: false, windows: true));
        Assert.AreEqual("permission denied", GoErrorText.DirectoryReadFailure(denied, isFile: false, windows: false));
        Assert.AreEqual("The system cannot find the file specified.", GoErrorText.DirectoryReadFailure(io, isFile: false, windows: true));
        Assert.AreEqual("no such file or directory", GoErrorText.DirectoryReadFailure(io, isFile: false, windows: false));
    }

    // The whole lines, as gdu 6.0.0 prints them on each platform.
    [TestMethod]
    [DataRow(false, false, "gdu: cannot read directory '/p': Permission denied")]
    [DataRow(false, true, "gdu: cannot read directory '/p': Access is denied.")]
    [DataRow(true, false, "gdu: cannot read directory '/p': Not a directory")]
    [DataRow(true, true, "gdu: cannot read directory '/p': The system cannot find the path specified.")]
    public void CannotReadDirectory_EachReasonAndPlatform_IsGdusLine(bool isFile, bool windows, string line) =>
        Assert.AreEqual(line, GoErrorText.CannotReadDirectory("/p", GoErrorText.DirectoryReadFailure(new UnauthorizedAccessException(), isFile, windows)));

    // As gdu does: BL-732 decides whether snip is stricter.
    [TestMethod]
    public void CannotReadDirectory_ControlCharactersInThePath_AreWrittenUnchanged() =>
        Assert.AreEqual("gdu: cannot read directory '/a\u001B[31mb\n\tc': Permission denied", GoErrorText.CannotReadDirectory("/a\u001B[31mb\n\tc", "permission denied"));
}
