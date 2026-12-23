using Snip.Walk;

namespace Snip.Fd;

/// <summary>The lines <c>--show-errors</c> prints and which problems are links to nothing.</summary>
[TestClass]
public sealed class FdWalkErrorTextTests
{
    private const int Win32Facility = unchecked((int)0x80070000);

    private static WalkProblem Unreadable(string path, Exception exception) => new(path, 1, WalkProblemKind.Unreadable, exception, null);

    private static WalkProblem NotFollowed(Exception exception) => new("l", 1, WalkProblemKind.LinkNotFollowed, exception, null);

    [TestMethod]
    public void Line_Loop_NamesTheLinkAndTheAncestor()
    {
        WalkProblem loop = new("s/a/up", 2, WalkProblemKind.LinkLoop, null, "s");

        Assert.AreEqual("[fd error]: File system loop found: s/a/up points to an ancestor s\n", FdWalkErrorText.Line(loop, windows: true));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Line_WindowsError_GivesWindowsMessageAndNumber()
    {
        WalkProblem problem = Unreadable("s\\locked", new UnauthorizedAccessException());

        Assert.AreEqual("[fd error]: s\\locked: Access is denied. (os error 5)\n", FdWalkErrorText.Line(problem, windows: true));
    }

    [TestMethod]
    [DataRow(false, 13)]
    [DataRow(true, 5)]
    public void Line_AccessRefused_GivesThePlatformsNumber(bool windows, int code)
    {
        StringAssert.EndsWith(FdWalkErrorText.Line(Unreadable("p", new UnauthorizedAccessException()), windows), $" (os error {code})\n");
    }

    [TestMethod]
    public void Line_OtherUnixErrorOrUnknownWindowsOne_GivesTheExceptionsNumber()
    {
        StringAssert.EndsWith(FdWalkErrorText.Line(Unreadable("p", new IOException("x", 40)), windows: false), " (os error 40)\n");
        StringAssert.EndsWith(FdWalkErrorText.Line(Unreadable("p", new IOException("x", 40)), windows: true), " (os error 40)\n");
    }

    [TestMethod]
    [DataRow("a\u001bb", "a\\x1Bb")]
    [DataRow("a\u009bb", "a\\x9Bb")]
    [DataRow("a\u202eb", "a\\u{202E}b")]
    [DataRow("a\U000E0041b", "a\\u{E0041}b")]
    [DataRow("a\tb é 文 🦀", "a\tb é 文 🦀")]
    public void Line_InvisibleCharacters_AreEscapedButATabIsNot(string path, string shown)
    {
        StringAssert.StartsWith(FdWalkErrorText.Line(Unreadable(path, new IOException("x", 1)), windows: false), $"[fd error]: {shown}: ");
    }

    [TestMethod]
    [DataRow(2, true)]
    [DataRow(3, true)]
    [DataRow(67, true)]
    [DataRow(5, false)]
    [DataRow(123, false)]
    [DataRow(1921, false)]
    public void IsLinkToNothing_OnWindows_IsTrueForWhatRustCallsNotFound(int code, bool expected)
    {
        Assert.AreEqual(expected, FdWalkErrorText.IsLinkToNothing(NotFollowed(new IOException("x", Win32Facility | code)), windows: true));
    }

    [TestMethod]
    public void IsLinkToNothing_OnUnix_IsTrueOnlyForEnoent()
    {
        Assert.IsTrue(FdWalkErrorText.IsLinkToNothing(NotFollowed(new IOException("x", 2)), windows: false));
        Assert.IsTrue(FdWalkErrorText.IsLinkToNothing(NotFollowed(new FileNotFoundException()), windows: false));
        Assert.IsTrue(FdWalkErrorText.IsLinkToNothing(NotFollowed(new DirectoryNotFoundException()), windows: false));
        Assert.IsFalse(FdWalkErrorText.IsLinkToNothing(NotFollowed(new IOException("x", 40)), windows: false));
    }

    [TestMethod]
    public void IsLinkToNothing_MissingDirectoryThatIsNoLink_IsFalse()
    {
        Assert.IsFalse(FdWalkErrorText.IsLinkToNothing(Unreadable("p", new DirectoryNotFoundException()), windows: true));
    }
}
