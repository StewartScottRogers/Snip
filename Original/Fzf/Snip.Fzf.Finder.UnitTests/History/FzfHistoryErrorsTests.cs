namespace Snip.Fzf.Finder.History;

/// <summary>Every message was measured with fzf 0.76.0, on Windows 11 and in WSL (2026-12-21).</summary>
[TestClass]
public sealed class FzfHistoryErrorsTests
{
    private const int WindowsInvalidName = unchecked((int)0x8007007B);
    private const int LinuxNotADirectory = 20;

    [TestMethod]
    [DataRow(true, "invalid history file: read d: Incorrect function.")]
    [DataRow(false, "invalid history file: read d: is a directory")]
    public void ForDirectory_EachPlatform_HasGosWords(bool isWindows, string message) =>
        Assert.AreEqual(message, FzfHistoryErrors.ForDirectory("d", isWindows).Message);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void ForOpening_ARefusedFile_SaysPermissionDenied(bool isWindows) =>
        Assert.AreEqual("permission denied: h", FzfHistoryErrors.ForOpening("h", new UnauthorizedAccessException(), isWindows).Message);

    [TestMethod]
    public void ForOpening_AMissingFileOrFolderOffWindows_SaysNoSuchFile()
    {
        Assert.AreEqual("invalid history file: open h: no such file or directory", UnixMessage(new FileNotFoundException()));
        Assert.AreEqual("invalid history file: open h: no such file or directory", UnixMessage(new DirectoryNotFoundException()));
    }

    [TestMethod]
    public void ForOpening_OtherFailuresOffWindows_HaveGosWords()
    {
        Assert.AreEqual("invalid history file: open h: file name too long", UnixMessage(new PathTooLongException()));
        Assert.AreEqual("invalid history file: open h: invalid argument", UnixMessage(new ArgumentException("NUL")));
    }

    [TestMethod]
    public void ForOpening_AnErrorNumberOffWindows_StartsInLowerCase()
    {
        string message = UnixMessage(new IOException("x", LinuxNotADirectory));

        string reason = message["invalid history file: open h: ".Length..];
        Assert.IsTrue(char.IsLower(reason[0]), message);
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Linux | OperatingSystems.OSX)]
    public void ForOpening_AFileUsedAsAFolder_SaysNotADirectory() =>
        Assert.AreEqual("invalid history file: open h: not a directory", UnixMessage(new IOException("x", LinuxNotADirectory)));

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void ForOpening_FailuresOnWindows_HaveItsOwnWords()
    {
        Assert.AreEqual("invalid history file: open h: The system cannot find the file specified.", WindowsMessage(new FileNotFoundException()));
        Assert.AreEqual("invalid history file: open h: The system cannot find the path specified.", WindowsMessage(new DirectoryNotFoundException()));
        Assert.AreEqual("invalid history file: open h: The filename or extension is too long.", WindowsMessage(new PathTooLongException()));
        Assert.AreEqual(
            "invalid history file: open h: The filename, directory name, or volume label syntax is incorrect.",
            WindowsMessage(new IOException("x", WindowsInvalidName)));
    }

    [TestMethod]
    public void ForOpening_ANulInThePathOnWindows_SaysInvalidArgument() =>
        Assert.AreEqual("invalid history file: open h: invalid argument", WindowsMessage(new ArgumentException("NUL")));

    private static string UnixMessage(Exception error) => FzfHistoryErrors.ForOpening("h", error, isWindows: false).Message;

    private static string WindowsMessage(Exception error) => FzfHistoryErrors.ForOpening("h", error, isWindows: true).Message;
}
