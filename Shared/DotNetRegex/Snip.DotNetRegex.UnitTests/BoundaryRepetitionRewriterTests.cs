using System.Text.RegularExpressions;

namespace Snip.DotNetRegex;

[TestClass]
public sealed class BoundaryRepetitionRewriterTests
{
    [TestMethod]
    [DataRow("[^a-z]+\\b-", "[\\s\\S-[a-z]]+\\b-")]
    [DataRow("[^a-z]{2,}?\\b-", "[\\s\\S-[a-z]]{2,}?\\b-")]
    [DataRow("(?:[^_a])*\\b", "(?:[\\s\\S-[_a]])*\\b")]
    [DataRow("(?x)[^a] +\\b", "(?x)[\\s\\S-[a]] +\\b")]
    [DataRow("[^\\u00E9\u00EA]+\\b", "[\\s\\S-[\\u00E9\u00EA]]+\\b")]
    [DataRow("\\W+\\B", "[\\s\\S-[\\w]]+\\B")]
    [DataRow("[^\\w]+\\B", "[\\s\\S-[\\w]]+\\B")]
    [DataRow("[\\D]+\\B", "[\\s\\S-[\\d]]+\\B")]
    [DataRow("\\P{Nd}+\\B", "[\\s\\S-[\\d]]+\\B")]
    [DataRow("[^\\p{Nd}]+\\B", "[\\s\\S-[\\d]]+\\B")]
    [DataRow("-+\\B", "[\\s\\S-[^-]]+\\B")]
    [DataRow("(?:-|)-\\B", "(?:[\\s\\S-[^-]]|)-\\B")]
    [DataRow("\\.{2,}\\B", "[\\s\\S-[^\\.]]{2,}\\B")]
    [DataRow("[\\u002D]+?\\B", "[\\s\\S-[^\\u002D]]+?\\B")]
    [DataRow("[,-,]+\\B", "[\\s\\S-[^,]]+\\B")]
    [DataRow("(?>-+)\\B", "(?>[\\s\\S-[^-]]+)\\B")]
    [DataRow("(?<1>-+)(?(1)-+|x)\\B", "(?<1>[\\s\\S-[^-]]+)(?(1)[\\s\\S-[^-]]+|x)\\B")]
    public void Rewrite_RepetitionThatDotNetDoesNotGiveBack_IsWrittenAsAllWithoutSome(string expression, string expected) =>
        Assert.AreEqual(expected, BoundaryRepetitionRewriter.Rewrite(expression, RegexOptions.None));

    [TestMethod]
    [DataRow("[^a-z]+-")]
    [DataRow("[^a-z]\\b")]
    [DataRow("\\b[^a-z]")]
    [DataRow("[^a-z]+\\B")]
    [DataRow("\\W+\\b")]
    [DataRow("\\w+\\b")]
    [DataRow("\\w+\\B")]
    [DataRow("-+\\b")]
    [DataRow("a+\\B")]
    [DataRow("\\u0061+\\B")]
    [DataRow(".+\\B")]
    [DataRow("[- ]+\\B")]
    [DataRow("-\\B")]
    [DataRow("[a-z]+\\b")]
    [DataRow("[^a-z ]+\\b")]
    [DataRow("[^a\\u002D]+\\b")]
    [DataRow("[^\\W]+\\b")]
    [DataRow("[^a-z]+[\\b]")]
    [DataRow("(-)(?>(x))(?:\\k<1>)?\\12+\\c-\\b")]
    [DataRow("(?>(x))(?:\\k<1>)(?(1)x)\\B")]
    public void Rewrite_OtherExpression_StaysAsItIs(string expression) =>
        Assert.AreEqual(expression, BoundaryRepetitionRewriter.Rewrite(expression, RegexOptions.None));
}
