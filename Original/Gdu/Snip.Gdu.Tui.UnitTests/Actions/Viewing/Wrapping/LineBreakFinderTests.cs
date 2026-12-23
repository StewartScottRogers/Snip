using System.Text;

namespace Snip.Gdu.Tui.Actions.Viewing.Wrapping;

/// <summary>The rules of UAX #14 as uniseg v0.4.7 has them; the expected breaks follow its table.</summary>
[TestClass]
public sealed class LineBreakFinderTests
{
    [TestMethod]
    [DataRow("a b", "a ÷b")]
    [DataRow("  a  b", "  ÷a  ÷b")]
    [DataRow("a )b ( c", "a )b ÷( c")]
    [DataRow("a-b -5", "a-÷b -5")]
    [DataRow("$5 $(5) $(x) 5% a%", "$5 ÷$(5) ÷$÷(x) ÷5% ÷a%")]
    [DataRow("1,2/3)% ,5 a/5", "1,2/3)% ,÷5 ÷a/÷5")]
    [DataRow("\"( a\" (b", "\"( a\" (b")]
    [DataRow("日本。「あぁ", "日÷本。÷「あぁ")]
    [DataRow("a(b「c", "a(b÷「c")]
    [DataRow(") \u3005", ") \u3005")]
    [DataRow("a—— —b", "a÷—— —÷b")]
    [DataRow("a\u00A0b \u00A0c-\u00A0d", "a\u00A0b ÷\u00A0c-÷\u00A0d")]
    [DataRow("a\u200Bb\u200B c\u200B!", "a\u200B÷b\u200B ÷c\u200B÷!")]
    [DataRow("a \u2060 b", "a \u2060 ÷b")]
    [DataRow("a\u00B4b", "a÷\u00B4b")]
    [DataRow("a… …", "a… ÷…")]
    [DataRow("e\u0301 \u0301a\u200B\u0301", "e\u0301 ÷\u0301a\u200B÷\u0301")]
    [DataRow("\u0301a", "\u0301a")]
    [DataRow("a\rb\u2028\u0301", "a\r=b\u2028=\u0301")]
    [DataRow("€日5日%", "€日÷5÷日%")]
    [DataRow("a\u2015b\u2009c", "a\u2015÷b\u2009÷c")]
    public void Next_Text_BreaksWhereMarked(string text, string expected)
    {
        LineBreakFinder finder = new();
        Rune[] runes = [.. text.EnumerateRunes()];
        StringBuilder marked = new();
        for (int index = 0; index < runes.Length; index++)
        {
            marked.Append(finder.Next(runes[index], index + 1 < runes.Length ? runes[index + 1] : null) switch
            {
                LineBreak.Allowed => "÷",
                LineBreak.Mandatory => "=",
                _ => string.Empty,
            });
            marked.Append(runes[index]);
        }

        Assert.AreEqual(expected, marked.ToString());
    }
}
