namespace Snip.Ripgrep.Matcher.Pcre2;

[TestClass]
public sealed class Pcre2CursorTests
{
    [TestMethod]
    public void TakeCodePoint_HalfASurrogatePair_IsTheReplacementCharacter()
    {
        Pcre2Cursor cursor = new("\uD83D\uDE00\uD83Da");

        int[] read = [cursor.TakeCodePoint(), cursor.TakeCodePoint(), cursor.TakeCodePoint()];

        CollectionAssert.AreEqual(new[] { 0x1F600, 0xFFFD, 'a' }, read);
        Assert.IsTrue(cursor.IsAtEnd);
        Assert.AreEqual(0xFFFD, cursor.CurrentRune.Value);
        Assert.AreEqual('\0', cursor.Peek(3));
    }

    [TestMethod]
    public void TakeWhile_Most_ReadsNoMore()
    {
        Pcre2Cursor cursor = new("111a");

        Assert.AreEqual("11", cursor.TakeWhile(char.IsAsciiDigit, most: 2));
        Assert.AreEqual("1", cursor.TakeWhile(char.IsAsciiDigit));
        Assert.AreEqual(string.Empty, cursor.TakeWhile(char.IsAsciiDigit));
    }
}
