namespace Snip.Duff;

// A name ends at its first NUL as in duff 0.5.2 src/duffutil.c read_path, whose names are C strings.
// duff has no Windows build: the line ends and the byte order mark there are ADR-0382.
[TestClass]
public sealed class DuffNameInputTests
{
    private const string Mark = "\uFEFF";

    [TestMethod]
    [DataRow("a\nb\n", '\n', "a|b")]
    [DataRow("a\nb", '\n', "a|b")]
    [DataRow("a\n\nb c\0", '\0', "a\n\nb c")]
    [DataRow("a\n\n", '\n', "a|")]
    [DataRow("", '\n', "")]
    public void ReadNames_SplitsOnTheTerminator(string input, char terminator, string expected)
    {
        Assert.AreEqual(expected, Read(input, terminator, isWindows: false));
        Assert.AreEqual(expected, Read(input, terminator, isWindows: true));
    }

    [TestMethod]
    [DataRow("a\r\nb\r\n", "a|b")]
    [DataRow("a\r\nb\r", "a|b")]
    [DataRow("a\r\nb", "a|b")]
    [DataRow("a\r\r\n", "a\r")]
    [DataRow("\r\na\n", "|a")]
    [DataRow("\r", "")]
    [DataRow("a\rb\n", "a\rb")]
    [DataRow("a\r\n\r\n", "a|")]
    public void ReadNames_LinesOnWindows_LoseOneCarriageReturnBeforeTheirEnd(string input, string expected) =>
        Assert.AreEqual(expected, Read(input, '\n', isWindows: true));

    [TestMethod]
    [DataRow("a\r\nb\r", '\n', false, "a\r|b\r")]
    [DataRow("a\r\0b\r\nc\0\r\n", '\0', true, "a\r|b\r\nc|\r\n")]
    [DataRow("a\r\0b\r\nc\0\r\n", '\0', false, "a\r|b\r\nc|\r\n")]
    public void ReadNames_OffWindowsOrNullTerminated_KeepEveryCarriageReturn(string input, char terminator, bool isWindows, string expected) =>
        Assert.AreEqual(expected, Read(input, terminator, isWindows));

    [TestMethod]
    [DataRow("\0a\nb\n", "|b")]
    [DataRow("a\0x\nb\n", "a|b")]
    [DataRow("a\0\nb\0\0\n", "a|b")]
    [DataRow("a\0b\0c\0", "a")]
    public void ReadNames_NulInALine_EndsTheNameThere(string input, string expected)
    {
        Assert.AreEqual(expected, Read(input, '\n', isWindows: false));
        Assert.AreEqual(expected, Read(input, '\n', isWindows: true));
    }

    [TestMethod]
    public void ReadNames_NulBeforeTheLineEndOnWindows_StillEndsTheName() =>
        Assert.AreEqual("a|b", Read("a\0\r\nb\0x\r\n", '\n', isWindows: true));

    [TestMethod]
    [DataRow(Mark + "a\r\nb\r\n", "a|b")]
    [DataRow(Mark + "d/\n", "d/")]
    [DataRow(Mark, "")]
    [DataRow(Mark + Mark + "a\n", Mark + "a")]
    [DataRow("a\n" + Mark + "b\n", "a|" + Mark + "b")]
    public void ReadNames_ByteOrderMarkOnWindows_IsDroppedFromTheStart(string input, string expected) =>
        Assert.AreEqual(expected, Read(input, '\n', isWindows: true));

    [TestMethod]
    [DataRow('\n', false)]
    [DataRow('\0', false)]
    [DataRow('\0', true)]
    public void ReadNames_ByteOrderMarkOffWindowsOrNullTerminated_IsKept(char terminator, bool isWindows) =>
        Assert.AreEqual(Mark + "a", Read(Mark + "a", terminator, isWindows));

    [TestMethod]
    public void ReadNames_ANameThatBeginsWithTheMark_KeepsIt()
    {
        FakeDuffFileSystem files = new FakeDuffFileSystem().AddFile(Mark + "a", "x").AddDirectory(Mark + "d").AddFile("a", "y");

        Assert.AreEqual(Mark + "a|a", Read(Mark + "a\r\na\r\n", '\n', isWindows: true, files));
        Assert.AreEqual(Mark + "d/", Read(Mark + "d/\n", '\n', isWindows: true, files));
    }

    [TestMethod]
    public void ReadNames_ANameWithTheMarkThatMayNotBeRead_KeepsIt()
    {
        FakeDuffFileSystem files = new FakeDuffFileSystem().AddFailure("status:" + Mark + "a", new UnauthorizedAccessException());

        Assert.AreEqual(Mark + "a", Read(Mark + "a\n", '\n', isWindows: true, files));
    }

    [TestMethod]
    [DataRow("a", "a")]
    [DataRow("", "")]
    [DataRow("\0a", "")]
    [DataRow("a\0b\0c", "a")]
    [DataRow("a\0", "a")]
    public void EndAtNul_KeepsWhatACStringHolds(string text, string expected) =>
        Assert.AreEqual(expected, DuffNameInput.EndAtNul(text));

    private static string Read(string input, char terminator, bool isWindows, FakeDuffFileSystem? files = null)
    {
        using StringReader reader = new(input);
        return string.Join('|', new DuffNameInput(files ?? new FakeDuffFileSystem(), isWindows).ReadNames(reader, terminator));
    }
}
