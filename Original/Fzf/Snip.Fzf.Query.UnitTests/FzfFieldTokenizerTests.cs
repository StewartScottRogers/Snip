using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfFieldTokenizerTests
{
    [TestMethod]
    public void Tokenize_Literal_SplitsAfterEachDelimiter()
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize("\U0001F600/b/", FzfFieldDelimiter.FromOption("/"));

        CollectionAssert.AreEqual(new[] { new FzfFieldToken("\U0001F600/", 0), new FzfFieldToken("b/", 2), new FzfFieldToken(string.Empty, 4) }, tokens.ToArray());
    }

    [TestMethod]
    public void Tokenize_EmptyLiteral_SplitsEveryRune()
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize("ab", FzfFieldDelimiter.FromOption(string.Empty));

        CollectionAssert.AreEqual(new[] { new FzfFieldToken("a", 0), new FzfFieldToken("b", 1) }, tokens.ToArray());
    }

    [TestMethod]
    [DataRow("a1b22c", new[] { "a1", "b22", "c" })]
    [DataRow("a1", new[] { "a1" })]
    public void Tokenize_Pattern_SplitsAfterEachMatch(string text, string[] expected)
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize(text, FzfFieldDelimiter.FromOption("[0-9]+"));

        CollectionAssert.AreEqual(expected, tokens.Select(token => token.Text).ToArray());
    }

    [TestMethod]
    public void Tokenize_Awk_KeepsBlanksAfterEachField()
    {
        IReadOnlyList<FzfFieldToken> tokens = FzfFieldTokenizer.Tokenize(" \ta b\t\nc ", FzfFieldDelimiter.Awk);

        CollectionAssert.AreEqual(new[] { new FzfFieldToken("a ", 2), new FzfFieldToken("b\t\n", 4), new FzfFieldToken("c ", 7) }, tokens.ToArray());
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    public void Tokenize_AwkBlank_HasNoField(string text)
    {
        Assert.IsEmpty(FzfFieldTokenizer.Tokenize(text, FzfFieldDelimiter.Awk));
    }

    [TestMethod]
    [DataRow("/", "a/b/", "a/b")]
    [DataRow("/", "a/b", "a/b")]
    [DataRow("", "ab", "ab")]
    [DataRow("[0-9]+", "a1b22", "a1b")]
    [DataRow("[0-9]+", "a1b", "a1b")]
    [DataRow("[0-9]+", "ab", "ab")]
    [DataRow(null, "a b \t", "a b")]
    public void StripLastDelimiter_RemovesTheTrailingDelimiter(string? delimiter, string text, string expected)
    {
        Assert.AreEqual(expected, FzfFieldTokenizer.StripLastDelimiter(text, FzfFieldDelimiter.FromOption(delimiter)));
    }

    [TestMethod]
    [DataRow(2, 2, "b", 2)]
    [DataRow(-1, -1, "c", 4)]
    [DataRow(null, null, "a/b/c", 0)]
    [DataRow(2, null, "b/c", 2)]
    [DataRow(null, -2, "a/b", 0)]
    [DataRow(-2, 3, "b/c", 2)]
    [DataRow(5, 5, "", 0)]
    [DataRow(-9, -9, "", 0)]
    [DataRow(5, null, "", 0)]
    [DataRow(-9, 1, "a", 0)]
    public void SelectFields_Range_MergesFieldsFromTheFirstOnesPrefix(int? begin, int? end, string text, int prefixLength)
    {
        IReadOnlyList<FzfFieldToken> fields = FzfFieldTokenizer.SelectFields("a/b/c", FzfFieldDelimiter.FromOption("/"), [new FzfFieldRange(begin, end)]);

        Assert.AreEqual(new FzfFieldToken(text, prefixLength), fields.Single());
    }

    [TestMethod]
    public void SelectFields_SeveralRanges_StripsOnlyTheLast()
    {
        IReadOnlyList<FzfFieldToken> fields = FzfFieldTokenizer.SelectFields("a/b/c", FzfFieldDelimiter.FromOption("/"), [new FzfFieldRange(1, 1), new FzfFieldRange(2, 2)]);

        CollectionAssert.AreEqual(new[] { new FzfFieldToken("a/", 0), new FzfFieldToken("b", 2) }, fields.ToArray());
    }

    [TestMethod]
    public void SelectFields_Awk_KeepsTrailingBlanks()
    {
        Assert.AreEqual(new FzfFieldToken("a ", 0), FzfFieldTokenizer.SelectFields("a b", FzfFieldDelimiter.Awk, [new FzfFieldRange(1, 1)]).Single());
    }

    [TestMethod]
    public void SelectFields_NoRange_IsEmpty()
    {
        Assert.IsEmpty(FzfFieldTokenizer.SelectFields("a/b", FzfFieldDelimiter.FromOption("/"), []));
    }
}
