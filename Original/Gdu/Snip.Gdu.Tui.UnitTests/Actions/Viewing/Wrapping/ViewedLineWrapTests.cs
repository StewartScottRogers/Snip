using Snip.Gdu.Tui.Screen;

namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>Every expected row in 80 columns was measured from gdu 6.0.0.</summary>
[TestClass]
public sealed class ViewedLineWrapTests
{
    [TestMethod]
    [DataRow(
        "The quick brown fox jumps over the lazy dog, then foo(bar,baz) goes on/and/on with-hyphens-in-it and 1,234.56 plus a|b|c x=y+z; {json:\"value\",other:[1,2,3]} what?yes!no $(cmd) %PATH% C:\\Windows\\System32\\drivers",
        "The quick brown fox jumps over the lazy dog, then foo(bar,baz) goes on/and/on ",
        "with-hyphens-in-it and 1,234.56 plus a|b|c x=y+z; {json:\"value\",other:[1,2,3]} ",
        "what?yes!no $(cmd) %PATH% C:\\Windows\\System32\\drivers")]
    [DataRow(
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaa}bbbb|cccc!dddd?eeee/ffff\\gggg-hhhh+iiii=jjjj,kkkk;llll:mmmm.nnnn&oooo@pppp#qqqq%rrrr(ssss)tttt[uuuu]vvvv\"wwww'xxxx$yyyy*zzzz~",
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaa}bbbb|cccc!dddd?eeee/ffff\\gggg-",
        "hhhh+iiii=jjjj,kkkk;llll:mmmm.nnnn&oooo@pppp#qqqq%rrrr(ssss)tttt[uuuu]vvvv\"wwww'",
        "xxxx$yyyy*zzzz~")]
    [DataRow(
        "a “quoted phrase” — with dashes–like this… and €100 or 50% off (see §3.2) «guillemets» naïve café 日本語、テスト。「かぎ」 mixed English と日本語 text!!  double  spaces   triple",
        "a “quoted phrase” — with dashes–like this… and €100 or 50% off (see §3.2) ",
        "«guillemets» naïve café 日本語、テスト。「かぎ」 mixed English と日本語 text!!  ",
        "double  spaces   triple")]
    [DataRow(
        "12345678901234567890 1234567890,123,456.789-1234567890/1234567890:1234567890;1234567890 ($123) (123)% 100$ -5 +5 a-5 x/5 \"5\" [5] {5}",
        "12345678901234567890 ",
        "1234567890,123,456.789-1234567890/1234567890:1234567890;1234567890 ($123) ",
        "(123)% 100$ -5 +5 a-5 x/5 \"5\" [5] {5}")]
    public void Rows_TextOf80Columns_AreGdus(string line, params string[] expected) => CollectionAssert.AreEqual(expected, Wrap(line, 80));

    [TestMethod]
    public void Rows_AWordTooLong_IsCutInTheMiddle() => CollectionAssert.AreEqual((string[])["xxxxx", "xxxxx", "xx"], Wrap(new string('x', 12), 5));

    [TestMethod]
    [DataRow("", 5, "")]
    [DataRow("ab cd", 5, "ab cd")]
    [DataRow("ab cd ", 5, "ab |cd ")]
    [DataRow("日本語", 3, "日|本|語")]
    [DataRow("日", 1, "|日")]
    [DataRow("cr one\rtwo\r", 20, "cr one\r|two\r")]
    [DataRow("e\u0301e\u0301e\u0301", 2, "e\u0301e\u0301|e\u0301")]
    [DataRow("\e[31mabc", 4, "\e[31m|abc")]
    [DataRow("a\tb\tc", 8, "a\tb\t|c")]
    [DataRow("aaa\tb", 4, "aaa\t|b")]
    public void Rows_NarrowColumns_BreakAsTviews(string line, int width, string expected) => Assert.AreEqual(expected, string.Join('|', Wrap(line, width)));

    [TestMethod]
    public void Draw_Tabs_AreSpacesToTheNextStop() => Assert.AreEqual("a   bcde    f", TextOf(ViewedLineWrap.Draw("a\tbcde\tf", default)));

    [TestMethod]
    public void Draw_ControlCharactersAndDirectionMarks_AreLeftOut() =>
        Assert.AreEqual("[31mred]0;t31mc1abidic", TextOf(ViewedLineWrap.Draw("\e[31mred\e]0;t\a\u009B31mc1\0\u007F\u0085a\u202Ebidi\u2066c\u200F", default)));

    private static string[] Wrap(string line, int width) => [.. ViewedLineWrap.Rows(line, width).Select(row => line.Substring(row.Start, row.Length))];

    private static string TextOf(StyledText text) => string.Concat(text.Cells.Select(cell => cell.Text));
}
