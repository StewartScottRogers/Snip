using System.Globalization;
using System.Text;
using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Catalogue;
using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Highlights with definitions that include themselves, push each other in long chains or search for ever.</summary>
[TestClass]
public sealed class HostileSyntaxTests
{
    private static readonly SyntaxRegex SearchesForEver = new("^(a|aa)+$", TimeSpan.FromMilliseconds(20));

    [TestMethod]
    public void ParseLine_ContextsThatIncludeThemselves_AreIncludedOnce()
    {
        string[] runs = HighlightingTestSyntax.Parse("""
              main:
                - include: main
                - include: other
                - match: a
                  scope: letter.a
              other:
                - include: main
                - match: b
                  scope: letter.b
            """, "ab\n");

        HighlightingTestSyntax.AssertRuns(new[] { "a=source.t letter.a", "b=source.t letter.b", "\\n=source.t" }, runs);
    }

    [TestMethod]
    public void ParseLine_IncludesThatDoubleAtEachLevel_AreRefused()
    {
        StringBuilder contexts = new("  main:\n    - include: c40\n  c0:\n    - match: a\n");
        for (int level = 1; level <= 40; level++)
        {
            contexts.Append(CultureInfo.InvariantCulture, $"  c{level}:\n    - include: c{level - 1}\n    - include: c{level - 1}\n");
        }

        SyntaxHighlightingException refused = Assert.ThrowsExactly<SyntaxHighlightingException>(() => HighlightingTestSyntax.Parse(contexts.ToString(), "a\n"));

        Assert.AreEqual("the contexts of a syntax include each other too often", refused.Message);
    }

    [TestMethod]
    [DataRow("prototype")]
    [DataRow("main")]
    public void ParseLine_LongChainOfContexts_IsLinked(string first)
    {
        const int Length = 20_000;
        StringBuilder contexts = new(first == "main" ? string.Empty : "  main:\n    - match: a\n");
        contexts.Append(CultureInfo.InvariantCulture, $"  {first}:\n    - match: b\n      push: c0\n");
        for (int link = 0; link < Length; link++)
        {
            contexts.Append(CultureInfo.InvariantCulture, $"  c{link}:\n    - match: b\n      push: c{link + 1}\n");
        }

        contexts.Append(CultureInfo.InvariantCulture, $"  c{Length}:\n    - match: b\n      scope: end\n");

        Assert.IsNotEmpty(HighlightingTestSyntax.Parse(contexts.ToString(), "bbb\n"));
    }

    [TestMethod]
    public void ParseLine_PatternsThatSearchForEver_AreGivenUpForTheRestOfTheText()
    {
        MatchPattern forEver = new(SearchesForEver, [], new Dictionary<int, IReadOnlyList<string>>(), null, null, 1);
        MatchPattern letter = forEver with { Regex = new SyntaxRegex("z"), Scope = ["letter.z"] };
        SyntaxDefinition syntax = new("T", "source.t", [], null, false, new Dictionary<string, string>(), new Dictionary<string, SyntaxContext>
        {
            ["main"] = new([], [], true, 0, false, [letter, forEver]),
        });
        string line = new string('a', 100) + "b\n";

        string[] runs = HighlightingTestSyntax.ParseWith(new LinkedSyntaxSet([syntax]), syntax, "z\n", line, line, line, "z\n");

        Assert.AreEqual("z=source.t letter.z", runs[0]);
        Assert.AreEqual("z\\n=source.t", runs[^1]);
    }

    [TestMethod]
    public void SelectForFirstLine_PatternsThatSearchForEver_EndsAfterThree()
    {
        SyntaxDefinition plain = SyntaxCatalogue.LoadPlainText();
        SyntaxDefinition forEver = plain with { FirstLineMatch = SearchesForEver };
        SyntaxDefinition matches = plain with { Name = "Matches", FirstLineMatch = new SyntaxRegex("b") };
        SyntaxMapping mapping = SyntaxMapping.FromOptions([], [], [], backslashSeparates: false);
        string line = new string('a', 100) + "b\n";

        Assert.AreEqual("Matches", new SyntaxSelector(new SyntaxCatalogue([matches, plain, forEver, forEver]), mapping).SelectForFirstLine(line)?.Name);
        Assert.IsNull(new SyntaxSelector(new SyntaxCatalogue([matches, forEver, forEver, forEver]), mapping).SelectForFirstLine(line));
    }
}
