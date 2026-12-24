using System.Text;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Loads definitions made to exhaust the stack, the memory or the time of whoever loads them: each is refused, quickly, with the line at fault.</summary>
[TestClass]
public sealed class SyntaxDefinitionLimitsTests
{
    private const string Contexts = "contexts:\n  main:\n    - match: ";

    /// <summary>The definitions and the problem each is refused for.</summary>
    public static IEnumerable<(string Text, string Problem)> TooMuch =>
    [
        (NestedMappings(200), "the document is nested too deeply"),
        ("a: " + Repeat("&a ", 200), "the document is nested too deeply"),
        ("a: " + new string('[', 200), "the flow collections are nested too deeply"),
        ("a: " + Repeat("{b: ", 200), "the flow collections are nested too deeply"),
        ("a: 'x\n" + Repeat("y\n", 3000), "this quoted scalar is not closed"),
        ("scope: a\n" + Contexts + "'" + new string('a', SyntaxDefinitionLimits.LongestPattern + 1) + "'\n", $"the pattern is longer than {SyntaxDefinitionLimits.LongestPattern} characters"),
        ("scope: a\nvariables:\n  v0: '" + new string('a', 1000) + "'\n" + Doubling(40) + Contexts + "'{{v40}}'\n", $"the pattern is longer than {SyntaxDefinitionLimits.LongestPattern} characters"),
        ("scope: a\nvariables:\n" + Chain(5000) + Contexts + "'{{v5000}}'\n", "the variables refer to each other too deeply"),
        ("scope: a\n" + Contexts + "'" + new string('(', 200) + "'\n", "the pattern's groups are nested too deeply"),
        ("scope: a\n" + Contexts + "'" + Repeat("[^", 200) + "'\n", "the pattern's groups are nested too deeply"),
        ("scope: a\nfirst_line_match: '" + new string('(', 200) + "'\ncontexts:\n  main: []\n", "the pattern's groups are nested too deeply"),
        (Aliases(60, repeats: 1), "the contexts are nested too deeply"),
        (Aliases(40, repeats: 4), $"the contexts hold more than {SyntaxDefinitionLimits.MostContextItems} items"),
        (RepeatedText(100_000, 200), $"the values come to more than {SyntaxDefinitionLimits.MostCharacters} characters"),
    ];

    [TestMethod]
    [DynamicData(nameof(TooMuch))]
    public void Load_TooMuch_IsRefused(string text, string problem)
    {
        SyntaxDefinitionException refused = Assert.ThrowsExactly<SyntaxDefinitionException>(() => SyntaxDefinitionLoader.Load(text, "x"));

        Assert.AreEqual(problem, refused.Problem);
    }

    [TestMethod]
    public void Load_VariablesThatRepeatNothing_IsReadOnce()
    {
        SyntaxDefinition syntax = SyntaxDefinitionLoader.Load("scope: a\nvariables:\n  v0: ''\n" + Doubling(60) + Contexts + "'x{{v60}}{{nope}}'\n", "x");

        Assert.AreEqual("x", ((MatchPattern)syntax.Contexts["main"].Patterns[0]).Regex.Source);
    }

    [TestMethod]
    public void Load_CapturesReferencesAndNestedMappings_AreCounted()
    {
        SyntaxDefinition syntax = SyntaxDefinitionLoader.Load("scope: a\n" + Contexts + "'(x)'\n      captures:\n        1: b\n      note: {f: {g: {h: i}}}\n      push: [main, main]\n", "x");

        Assert.HasCount(1, syntax.Contexts["main"].Patterns);
    }

    // Both must end soon, whatever they match.
    [TestMethod]
    [DataRow("a", '+')]
    [DataRow("a", '?')]
    public void Regex_LongRunOfQuantifiers_IsCompiledOrNeverMatches(string atom, char quantifier)
    {
        SyntaxRegex regex = new(atom + new string(quantifier, 5000));

        Assert.IsNotNull(regex.Search("aaa", 0));
    }

    [TestMethod]
    [DataRow("", 0)]
    [DataRow("a\\(\\[b", 0)]
    [DataRow("(a(b)c)(d)", 2)]
    [DataRow("a)(b", 1)]
    [DataRow("[(((]", 1)]
    [DataRow("([a[b\\]]&&[^c]])", 2)]
    [DataRow("x\\", 0)]
    public void Of_Pattern_GivesTheDeepestNesting(string pattern, int depth)
    {
        Assert.AreEqual(depth, OnigurumaPatternDepth.Of(pattern));
    }

    [TestMethod]
    public void Translate_NegatedClassesInsideEachOther_TakesTimeInProportion()
    {
        // Reading each inner class twice would double the time with every level.
        string translated = OnigurumaPatternTranslator.Translate(string.Concat(Enumerable.Repeat("[^a", 60)) + new string(']', 60));

        Assert.IsGreaterThan(60, translated.Length);
    }

    private static string Repeat(string text, int count) => new StringBuilder().Insert(0, text, count).ToString();

    private static string NestedMappings(int depth) =>
        string.Concat(Enumerable.Range(0, depth).Select(level => new string(' ', level) + "a:\n"));

    private static string Doubling(int count) =>
        string.Concat(Enumerable.Range(1, count).Select(number => $"  v{number}: '{{{{v{number - 1}}}}}{{{{v{number - 1}}}}}'\n"));

    private static string Chain(int count) =>
        "  v0: a\n" + string.Concat(Enumerable.Range(1, count).Select(number => $"  v{number}: '{{{{v{number - 1}}}}}'\n"));

    // Each context holds the one before it, by its alias, as often as asked.
    private static string Aliases(int depth, int repeats)
    {
        StringBuilder text = new("scope: a\nk0: &k0\n  - match: a\n");
        for (int level = 1; level <= depth; level++)
        {
            text.Append(System.Globalization.CultureInfo.InvariantCulture, $"k{level}: &k{level}\n");
            text.Insert(text.Length, $"  - match: a\n    push: *k{level - 1}\n", repeats);
        }

        return text.Append(System.Globalization.CultureInfo.InvariantCulture, $"contexts:\n  main: *k{depth}\n").ToString();
    }

    private static string RepeatedText(int length, int count) =>
        "scope: a\nk: &k '" + new string('a', length) + "'\ncontexts:\n  main:\n" + Repeat("    - match: b\n      scope: *k\n", count);
}
