namespace Snip.Duff;

[TestClass]
public sealed class UncertainNameTests
{
    [TestMethod]
    [DataRow("d/plain")]
    [DataRow("caf\u00e9 \U0001F480 \uFFFC\uFFFE")]
    [DataRow("")]
    public void Describe_ValidUnicode_IsCertain(string path)
    {
        Assert.IsNull(UncertainName.Describe(path, isGiven: true, isWindows: false, writesBytes: false));
        Assert.IsNull(UncertainName.Describe(path, isGiven: false, isWindows: true, writesBytes: true));
    }

    // From a directory U+FFFD can only be the name's own: a byte that is not UTF-8 is read as half a surrogate pair.
    [TestMethod]
    public void Describe_ReplacementCharacter_IsUncertainOnlyInAGivenPath()
    {
        Assert.IsNull(UncertainName.Describe("d/bad\uFFFD", isGiven: false, isWindows: false, writesBytes: true));
        Assert.AreEqual(
            "d\uFFFD/a is a name that may stand for another file's, because it holds U+FFFD",
            UncertainName.Describe("d\uFFFD/a", isGiven: true, isWindows: false, writesBytes: true));
    }

    // A [DataRow] cannot hold half a pair: its text is stored as UTF-8.
    [TestMethod]
    public void Describe_HalfASurrogatePair_IsNamedByItsByteOffWindows()
    {
        string path = new(['d', '\udcff', '/', '\ud83d', '\udc80', 'x', '\udc80', '\udc7f']);

        Assert.AreEqual("d\\xFF/\U0001F480x\\x80\\uDC7F is a name that is not valid Unicode", UncertainName.Describe(path, isGiven: false, isWindows: false, writesBytes: false));
        Assert.AreEqual("d\\uDCFF/\U0001F480x\\uDC80\\uDC7F is a name that is not valid Unicode", UncertainName.Describe(path, isGiven: true, isWindows: true, writesBytes: true));
    }

    [TestMethod]
    public void Describe_BytesThatCanBeWritten_AreCertain()
    {
        string bytes = new(['d', '\udcff', '/', '\udc80']);
        string halfPair = bytes + '\ud83d';

        Assert.IsNull(UncertainName.Describe(bytes, isGiven: true, isWindows: false, writesBytes: true));
        Assert.AreEqual("d\\xFF/\\x80\\uD83D is a name that is not valid Unicode", UncertainName.Describe(halfPair, isGiven: false, isWindows: false, writesBytes: true));
    }

    [TestMethod]
    public void Describe_HalfPairAtTheEndAndPastTheBytes_AreNamedAsUtf16()
    {
        string path = new(['\udd00', 'a', '\ud83d']);

        Assert.AreEqual("\\uDD00a\\uD83D is a name that is not valid Unicode", UncertainName.Describe(path, isGiven: false, isWindows: false, writesBytes: true));
    }
}
