namespace Snip.Miller.Formats.Abstractions;

/// <summary>Each width was measured with mlr 6.24.0, from the padding its XTAB writer gives a field name beside a ten-column one.</summary>
[TestClass]
public sealed class DisplayWidthTests
{
    [TestMethod]
    [DataRow("e\u0301", 1, DisplayName = "combining acute after a letter")]
    [DataRow("\u65E5", 2, DisplayName = "CJK ideograph")]
    [DataRow("\U0001F600", 2, DisplayName = "emoji")]
    [DataRow("\U0001F1EB\U0001F1F7", 2, DisplayName = "flag")]
    [DataRow("\U0001F1EB", 2, DisplayName = "lone regional indicator")]
    [DataRow("\u2764\uFE0F", 2, DisplayName = "symbol with emoji presentation")]
    [DataRow("\u2764", 1, DisplayName = "symbol")]
    [DataRow("\u00A9\uFE0F", 2, DisplayName = "copyright sign with emoji presentation")]
    [DataRow("\u00E9\uFE0F", 1, DisplayName = "letter with emoji presentation selector")]
    [DataRow("#\uFE0F\u20E3", 1, DisplayName = "keycap")]
    [DataRow("\U0001F468\u200D\U0001F469", 2, DisplayName = "zero width joiner sequence")]
    [DataRow("\U0001F44D\U0001F3FD", 2, DisplayName = "emoji with skin tone")]
    [DataRow("\U0001F3FD", 0, DisplayName = "lone skin tone modifier")]
    [DataRow("\u0001", 0, DisplayName = "control character")]
    [DataRow("a\u007F", 1, DisplayName = "delete")]
    [DataRow("a\tb", 2, DisplayName = "tab")]
    [DataRow("\u00B1", 1, DisplayName = "ambiguous width")]
    [DataRow("\u00AD", 0, DisplayName = "soft hyphen")]
    [DataRow("\u200B", 0, DisplayName = "zero width space")]
    [DataRow("\u200D", 0, DisplayName = "zero width joiner")]
    [DataRow("\u0301", 0, DisplayName = "lone combining acute")]
    [DataRow("\u1100\u1161", 2, DisplayName = "Hangul jamo syllable")]
    [DataRow("\u3000", 2, DisplayName = "ideographic space")]
    [DataRow("\uFF21", 2, DisplayName = "fullwidth letter")]
    [DataRow("", 0, DisplayName = "empty")]
    public void Of_Text_ReturnsMillersWidth(string text, int expected)
    {
        Assert.AreEqual(expected, DisplayWidth.Of(text));
    }

    [TestMethod]
    public void Of_BytesThatAreNotUtf8_CountsOneForEach() => Assert.AreEqual(3, DisplayWidth.Of("a\udcff\udc80"));
}
