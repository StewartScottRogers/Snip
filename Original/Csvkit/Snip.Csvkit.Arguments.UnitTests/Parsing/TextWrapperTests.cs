using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>Pins textwrap.wrap of CPython 3.14.11 (Lib/textwrap.py lines 157-345) as argparse calls it.</summary>
[TestClass]
public sealed class TextWrapperTests
{
    [TestMethod]
    [DataRow("", 10, new string[0], DisplayName = "empty")]
    [DataRow("aaa bbb", 4, new[] { "aaa", "bbb" }, DisplayName = "drops the space at a line end")]
    [DataRow("aaaa bbb", 4, new[] { "aaaa", "bbb" }, DisplayName = "drops the space at a line start")]
    [DataRow("12-34567890123", 5, new[] { "12-", "34567", "89012", "3" }, DisplayName = "breaks a long word after its hyphen")]
    [DataRow("-23456789", 4, new[] { "-234", "5678", "9" }, DisplayName = "a leading hyphen is no break")]
    [DataRow("--1234567", 5, new[] { "--123", "4567" }, DisplayName = "only hyphens before the hyphen")]
    [DataRow("abcde-fghijklmnop", 6, new[] { "abcde-", "fghijk", "lmnop" }, DisplayName = "a full line before a long word")]
    [DataRow("a well-known x--y", 7, new[] { "a well-", "known x", "--y" }, DisplayName = "hyphenated words split")]
    public void Wrap_Text_BreaksAsTextwrap(string text, int width, string[] expected)
    {
        List<string> lines = TextWrapper.Wrap(text, width);

        CollectionAssert.AreEqual(expected, lines);
    }
}
