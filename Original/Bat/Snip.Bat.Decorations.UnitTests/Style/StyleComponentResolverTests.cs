using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins StyleComponentResolver to bat 0.27.0's measured --style handling.</summary>
[TestClass]
public sealed class StyleComponentResolverTests
{
    private const StyleComponent Numbers = StyleComponent.LineNumbers;
    private const StyleComponent Grid = StyleComponent.Grid;

    [TestMethod]
    [DataRow(new string[0], StyleComponentResolver.DefaultComponents)]
    [DataRow(new[] { "default" }, StyleComponentResolver.DefaultComponents)]
    [DataRow(new[] { "full" }, StyleComponentResolver.FullComponents)]
    [DataRow(new[] { "full,plain" }, StyleComponentResolver.FullComponents)]
    [DataRow(new[] { "auto" }, StyleComponent.None)]
    [DataRow(new[] { "plain" }, StyleComponent.None)]
    [DataRow(new[] { "header" }, StyleComponent.HeaderFilename)]
    [DataRow(new[] { "header-filename,header-filesize" }, StyleComponent.HeaderFilename | StyleComponent.HeaderFilesize)]
    [DataRow(new[] { "changes,rule,snip" }, StyleComponent.Changes | StyleComponent.Rule | StyleComponent.Snip)]
    [DataRow(new[] { "default,-grid" }, StyleComponent.Changes | StyleComponent.HeaderFilename | Numbers | StyleComponent.Snip)]
    [DataRow(new[] { "-grid" }, StyleComponent.None)]
    [DataRow(new[] { "+grid" }, Grid)]
    [DataRow(new[] { "numbers", "+grid" }, Numbers | Grid)]
    [DataRow(new[] { "numbers", "grid" }, Grid)]
    [DataRow(new[] { "numbers,-numbers" }, StyleComponent.None)]
    [DataRow(new[] { "+numbers,grid" }, Numbers | Grid)]
    [DataRow(new[] { "grid,+numbers" }, Numbers | Grid)]
    public void Resolve_StyleLists_MatchBat(string[] lists, StyleComponent expected)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest(lists, false, false, 0, false));

        Assert.AreEqual(new StyleResolution(expected, false, null), resolution);
    }

    [TestMethod]
    [DataRow(new string[0], StyleComponentResolver.DefaultComponents)]
    [DataRow(new[] { "auto" }, StyleComponentResolver.DefaultComponents)]
    [DataRow(new[] { "full,-auto" }, StyleComponent.HeaderFilesize)]
    [DataRow(new[] { "-grid" }, StyleComponent.Changes | StyleComponent.HeaderFilename | Numbers | StyleComponent.Snip)]
    [DataRow(new[] { "+header-filesize" }, StyleComponentResolver.FullComponents)]
    [DataRow(new[] { "numbers", "+grid" }, Numbers | Grid)]
    [DataRow(new[] { "plain" }, StyleComponent.None)]
    public void Resolve_StyleListsAtATerminal_StartFromTheDefault(string[] lists, StyleComponent expected)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest(lists, false, false, 0, true));

        Assert.AreEqual(new StyleResolution(expected, false, null), resolution);
    }

    [TestMethod]
    public void Resolve_GridWithRule_RemovesRuleAndSaysSo()
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest(["grid,rule"], false, false, 0, false));

        Assert.AreEqual(new StyleResolution(Grid, true, null), resolution);
        Assert.AreEqual("Style 'rule' is a subset of style 'grid', 'rule' will not be visible.", StyleComponentResolver.RuleHiddenByGridWarning);
    }

    [TestMethod]
    [DataRow("nosuch", "Unknown style 'nosuch'")]
    [DataRow("", "Unknown style ''")]
    [DataRow("grid,+nosuch", "Unknown style 'nosuch'")]
    public void Resolve_UnknownStyle_ReportsBatsMessage(string list, string expected)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest([list], false, false, 0, false));

        Assert.AreEqual(new StyleResolution(StyleComponent.None, false, expected), resolution);
    }

    [TestMethod]
    [DataRow(true, false, 0, StyleComponent.None)]
    [DataRow(false, true, 0, Numbers)]
    [DataRow(false, false, 1, StyleComponent.None)]
    [DataRow(false, true, 2, StyleComponent.None)]
    public void Resolve_FlagsOverrideStyle_MatchBat(bool decorationsNever, bool numberOnly, int plainCount, StyleComponent expected)
    {
        StyleResolution resolution = StyleComponentResolver.Resolve(new StyleRequest(["full"], decorationsNever, numberOnly, plainCount, false));

        Assert.AreEqual(expected, resolution.Components);
    }

    [TestMethod]
    public void Resolve_NullRequest_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => StyleComponentResolver.Resolve(null!));
    }
}
