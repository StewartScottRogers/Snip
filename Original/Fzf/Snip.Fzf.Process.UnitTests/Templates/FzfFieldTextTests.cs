using System.Text.RegularExpressions;

namespace Snip.Fzf.Process.Templates;

/// <summary>fzf 0.76.0's <c>Tokenize</c>, <c>Transform</c> and the trailing-delimiter rule of <c>replacePlaceholder</c>.</summary>
[TestClass]
public sealed class FzfFieldTextTests
{
    [TestMethod]
    public void Split_Awk_SkipsLeadingBlanksAndKeepsTrailingOnes()
    {
        CollectionAssert.AreEqual(new[] { "a \t", "b\n", "c  " }, FzfFieldText.Split(" \ta \tb\nc  ", FzfPlaceholderDelimiter.Awk).ToArray());
    }

    [TestMethod]
    public void Split_AwkBlankText_HasNoFields()
    {
        Assert.IsEmpty(FzfFieldText.Split("   ", FzfPlaceholderDelimiter.Awk));
    }

    [TestMethod]
    public void Split_Literal_KeepsTheDelimiterAndAnEmptyLastField()
    {
        CollectionAssert.AreEqual(new[] { "a::", "b::", string.Empty }, FzfFieldText.Split("a::b::", FzfPlaceholderDelimiter.OfLiteral("::")).ToArray());
    }

    [TestMethod]
    public void Split_EmptyLiteral_SplitsEveryCharacter()
    {
        CollectionAssert.AreEqual(new[] { "a", "😀", "b" }, FzfFieldText.Split("a😀b", FzfPlaceholderDelimiter.OfLiteral(string.Empty)).ToArray());
    }

    [TestMethod]
    public void Split_Pattern_EndsFieldsAtMatchesWithNoEmptyLastField()
    {
        FzfPlaceholderDelimiter delimiter = FzfPlaceholderDelimiter.OfPattern(new Regex("[:;]+"));

        CollectionAssert.AreEqual(new[] { "x;", "y::", "z;" }, FzfFieldText.Split("x;y::z;", delimiter).ToArray());
        CollectionAssert.AreEqual(new[] { "x;", "y" }, FzfFieldText.Split("x;y", delimiter).ToArray());
    }

    [TestMethod]
    [DataRow("a:b:", ":", "a:b")]
    [DataRow("a:b", ":", "a:b")]
    [DataRow("a:b:", "", "a:b:")]
    public void StripLastDelimiter_Literal_RemovesItOnceAtTheEnd(string text, string literal, string expected)
    {
        Assert.AreEqual(expected, FzfFieldText.StripLastDelimiter(text, FzfPlaceholderDelimiter.OfLiteral(literal)));
    }

    [TestMethod]
    [DataRow("a;:b;;", "a;:b")]
    [DataRow("a;:b", "a;:b")]
    [DataRow("ab", "ab")]
    public void StripLastDelimiter_Pattern_RemovesTheLastMatchOnlyAtTheEnd(string text, string expected)
    {
        Assert.AreEqual(expected, FzfFieldText.StripLastDelimiter(text, FzfPlaceholderDelimiter.OfPattern(new Regex("[:;]+"))));
    }

    [TestMethod]
    public void StripLastDelimiter_Awk_KeepsTheText()
    {
        Assert.AreEqual("a  ", FzfFieldText.StripLastDelimiter("a  ", FzfPlaceholderDelimiter.Awk));
    }

    [TestMethod]
    public void SplitAndStripLastDelimiter_Pattern_LeaveOutAnEmptyMatchWhereThePreviousOneEnded()
    {
        FzfPlaceholderDelimiter delimiter = FzfPlaceholderDelimiter.OfPattern(new Regex("b*"));

        CollectionAssert.AreEqual(new[] { string.Empty, "abb", "a" }, FzfFieldText.Split("abba", delimiter).ToArray());
        Assert.AreEqual("a", FzfFieldText.StripLastDelimiter("abb", delimiter));
    }

    [TestMethod]
    [DataRow("-1", "c")]
    [DataRow("-3..-2", "a b ")]
    [DataRow("..-2", "a b ")]
    [DataRow("-2..", "b c")]
    [DataRow("4", "")]
    [DataRow("-4", "")]
    [DataRow("3,1", "ca ")]
    [DataRow("2..9", "b c")]
    public void Pick_Ranges_JoinsThePickedFields(string ranges, string expected)
    {
        Assert.AreEqual(expected, FzfFieldText.Pick("a b c", FzfPlaceholderDelimiter.Awk, FzfFieldRange.ParseList(ranges)!));
    }
}
