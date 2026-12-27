namespace Snip.Fzf.Query;

/// <summary>A <c>-d</c> expression is matched as Go matches it. The expected fields are what fzf 0.76.0 prints for <c>--accept-nth '&lt;{1}&gt;&lt;{2}&gt;...'</c>.</summary>
[TestClass]
public sealed class FzfGoRegexDelimiterTests
{
    [TestMethod]
    [Timeout(60000)]
    [DataRow("(-{0,2}?)+?[ab]??|-{0,2}x?[^a]*", "aabb", new[] { "", "a", "a", "b", "b" })]
    [DataRow("(?:(?:(?:x)*)+?|)+", "-a-b", new[] { "", "-", "a", "-", "b" })]
    [DataRow("x*|b", "aabb", new[] { "", "a", "a", "b", "b" })]
    [DataRow("b*|x", "abba", new[] { "", "a", "a" })]
    public void Tokenize_RepetitionsOfWhatCanMatchNoText_GivesFzfsFields(string pattern, string text, string[] fields)
    {
        FzfFieldDelimiter delimiter = FzfFieldDelimiter.FromOption(pattern);

        string[] actual = [.. FzfFieldTokenizer.Tokenize(text, delimiter).Select(token => FzfFieldTokenizer.StripLastDelimiter(token.Text, delimiter))];

        CollectionAssert.AreEqual(fields, actual);
    }

    [TestMethod]
    [DataRow("(?=a)")]
    [DataRow("(a)\\1")]
    public void FromOption_ExpressionGoRefuses_IsLiteral(string value)
    {
        Assert.AreEqual(value, FzfFieldDelimiter.FromOption(value).Literal);
    }

    [TestMethod]
    public void Tokenize_EndAnchor_MatchesOnlyAtTheVeryEnd()
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize("a-\n", FzfFieldDelimiter.FromOption("-$"));

        CollectionAssert.AreEqual(new[] { "a-\n" }, tokens.Select(token => token.Text).ToArray());
    }
}
