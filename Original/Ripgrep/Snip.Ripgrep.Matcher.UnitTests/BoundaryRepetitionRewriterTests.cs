using System.Text.RegularExpressions;

namespace Snip.Ripgrep.Matcher;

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
    public void Rewrite_OtherExpression_StaysAsItIs(string expression) =>
        Assert.AreEqual(expression, BoundaryRepetitionRewriter.Rewrite(expression, RegexOptions.None));

    [TestMethod]
    [DataRow("[^a-z]+\\b-", 2, 4)]
    [DataRow("[^a-z]+?\\b-", 2, 4)]
    [DataRow("(?i)[^k]+\\b-", 0, 6)]
    [DataRow("\\D+\\B.", 0, 2)]
    [DataRow(" +\\B|2-", 4, 2)]
    public void FindInContext_RepetitionBeforeABoundary_GivesBackCharacters(string expression, int index, int length)
    {
        CapturedMatch? match = new CompiledPattern(expression, RegexOptions.CultureInvariant, new MatcherOptions()).FindInContext("aa 12-x", 0);

        Assert.IsNotNull(match);
        Assert.AreEqual((index, length), (match.Span.Index, match.Span.Length));
    }
}
