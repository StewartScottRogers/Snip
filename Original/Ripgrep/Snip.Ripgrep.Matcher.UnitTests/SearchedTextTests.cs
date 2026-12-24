namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class SearchedTextTests
{
    [TestMethod]
    [DataRow("caf\u00E9", new byte[] { 0x63, 0x61, 0x66, 0xC3, 0xA9 }, false)]
    [DataRow("caf\uFFFF", new byte[] { 0x63, 0x61, 0x66, 0xE9 }, true)]
    [DataRow("\uFFFF\uFFFFa", new byte[] { 0xFF, 0xFE, 0x61 }, true)]
    [DataRow("\uFFFF", new byte[] { 0xF0, 0x9F, 0x98 }, true)]
    [DataRow("\uFFFF", new byte[] { 0xEF, 0xBF, 0xBF }, false)]
    [DataRow("", new byte[0], false)]
    public void Decode_Bytes_MarksThoseThatAreNotUtf8(string expected, byte[] bytes, bool hasInvalidBytes) =>
        Assert.AreEqual(new SearchedText(expected, hasInvalidBytes), SearchedText.Decode(bytes));

    [TestMethod]
    public void FromString_Text_HasNoInvalidBytes() => Assert.AreEqual(new SearchedText("a\uFFFF", HasInvalidBytes: false), SearchedText.FromString("a\uFFFF"));

    [TestMethod]
    public void FromString_Null_Throws() => Assert.ThrowsExactly<ArgumentNullException>(() => SearchedText.FromString(null!));

    [TestMethod]
    [DataRow("ab\u00E9\uFFFF", false)]
    [DataRow("a\uD83D\uDE00", true)]
    public void HasSupplementary_Text_TellsOfCharactersPastFfff(string text, bool expected) => Assert.AreEqual(expected, SearchedText.FromString(text).HasSupplementary);
}
