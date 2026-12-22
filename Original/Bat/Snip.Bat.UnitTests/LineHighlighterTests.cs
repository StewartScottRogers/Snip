using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Highlighting;
using Snip.Bat.Themes.Selection;

namespace Snip.Bat;

/// <summary>Checks how a line is cut into styled runs over syntaxes made for the case.</summary>
[TestClass]
public sealed class LineHighlighterTests
{
    [TestMethod]
    public void Highlight_MatchEndingInsideASurrogatePair_KeepsTheCharacterWhole()
    {
        LineHighlighter highlighter = Create("- match: '.'\n      scope: keyword");

        string[] texts = [.. highlighter.Highlight("😀a\n").Select(region => region.Text)];

        CollectionAssert.AreEqual(new[] { "😀", "a", "\n" }, texts);
    }

    [TestMethod]
    public void Highlight_ContextThatDoesNotExist_IsABatError()
    {
        LineHighlighter highlighter = Create("- match: x\n      push: absent");

        BatErrorException error = Assert.ThrowsExactly<BatErrorException>(() => highlighter.Highlight("x\n"));

        Assert.AreEqual("a context the definition pushes or sets does not exist", error.Message);
    }

    private static LineHighlighter Create(string pattern)
    {
        SyntaxDefinition syntax = SyntaxDefinitionLoader.Load($"name: T\nscope: source.t\ncontexts:\n  main:\n    {pattern}\n", "T");
        return new LineHighlighter(new LinkedSyntaxSet([syntax]), syntax, EmbeddedThemes.Load(ThemeSelector.DefaultDarkTheme));
    }
}
