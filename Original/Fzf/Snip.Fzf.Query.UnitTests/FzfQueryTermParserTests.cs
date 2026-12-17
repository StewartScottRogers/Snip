using Snip.Fzf.Options;

namespace Snip.Fzf.Query;

[TestClass]
public sealed class FzfQueryTermParserTests
{
    [TestMethod]
    [DataRow("  a b  ", "a b")]
    [DataRow("a\\ ", "a\\ ")]
    [DataRow("a\\   ", "a\\ ")]
    [DataRow("   ", "")]
    public void TrimExtended_KeepsAnEscapedTrailingSpace(string query, string expected)
    {
        Assert.AreEqual(expected, FzfQueryTermParser.TrimExtended(query));
    }

    [TestMethod]
    public void ParseExtended_SmartCase_IsPerTerm()
    {
        IReadOnlyList<IReadOnlyList<FzfQueryTerm>> sets = FzfQueryTermParser.ParseExtended("Main rs", true, FzfCaseMode.Smart, true);

        CollectionAssert.AreEqual(new[] { true, false }, sets.Select(set => set.Single().CaseSensitive).ToArray());
        Assert.AreEqual("Main", sets[0].Single().Text);
    }

    [TestMethod]
    public void ParseExtended_InverseUpperCase_StaysCaseSensitive()
    {
        FzfQueryTerm term = FzfQueryTermParser.ParseExtended("!RS$", true, FzfCaseMode.Smart, true).Single().Single();

        Assert.AreEqual((FzfQueryTermKind.Suffix, true, "RS", true), (term.Kind, term.Inverse, term.Text, term.CaseSensitive));
    }

    [TestMethod]
    public void ParseBasic_IgnoreCase_LowersTheQuery()
    {
        FzfQueryTerm term = FzfQueryTermParser.ParseBasic("Ma In", true, FzfCaseMode.Ignore, false).Single().Single();

        Assert.AreEqual(("ma in", false, false), (term.Text, term.CaseSensitive, term.Normalize));
    }
}
