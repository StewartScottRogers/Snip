using Snip.Bat.Syntax.Definitions;
using Snip.Bat.Syntax.Selection.Mapping;

namespace Snip.Bat.Syntax.Selection.Catalogue;

[TestClass]
public sealed class LanguageListTests
{
    private static readonly Lazy<SyntaxCatalogue> Embedded = new(SyntaxCatalogue.LoadEmbedded);

    [TestMethod]
    public void Format_EmbeddedSyntaxesWithNoHomeVariables_PrintsBatsLinesForThem()
    {
        SyntaxCatalogue catalogue = Embedded.Value;
        HashSet<string> listedNames = [.. catalogue.Syntaxes.Where(syntax => !syntax.Hidden && syntax.FileExtensions.Count > 0).Select(syntax => syntax.Name)];
        string[] measured = MeasuredBatLanguageList.Text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n');
        // bat lists "v" under Verilog, which Snip cannot embed (no licence, Bat.md); without it test.v selects
        // SystemVerilog, so SystemVerilog keeps the extension bat's conflict filter gave to Verilog.
        string expected = string.Concat(measured
            .Where(line => listedNames.Contains(line[..line.IndexOf(':', StringComparison.Ordinal)]))
            .Select(line => (line == "SystemVerilog:sv,svh,vh" ? "SystemVerilog:sv,v,svh,vh" : line) + "\n"));

        string actual = LanguageList.Format(catalogue, BatBuiltinMappings.For(MappingPlatform.Windows, _ => null));

        Assert.AreEqual(expected, actual);
        Assert.Contains("SystemVerilog:sv,svh,vh", measured);
    }

    [TestMethod]
    public void Format_EmbeddedSyntaxes_LeavesOutOnlyTheSyntaxesSnipDoesNotEmbed()
    {
        string[] measuredNames = [.. MeasuredBatLanguageList.Text.ReplaceLineEndings("\n").TrimEnd('\n').Split('\n').Select(line => line[..line.IndexOf(':', StringComparison.Ordinal)])];

        string[] printedNames = [.. LanguageList.Format(Embedded.Value, BatBuiltinMappings.For(MappingPlatform.Windows, _ => null)).TrimEnd('\n').Split('\n').Select(line => line[..line.IndexOf(':', StringComparison.Ordinal)])];

        CollectionAssert.IsSubsetOf(printedNames, measuredNames);
        Assert.HasCount(188, measuredNames);
    }

    [TestMethod]
    public void Format_EmbeddedSyntaxesWithAnEmptyExtensionList_AreLeftOutAsBatLeavesThemOut()
    {
        string[] emptyListNames = ["ACUCOBOL", "OpenCOBOL", "Unit Test Report", "R Console"];
        SyntaxDefinition[] syntaxes = [.. Embedded.Value.Syntaxes.Where(syntax => emptyListNames.Contains(syntax.Name))];
        string[] measured = MeasuredBatLanguageList.Text.ReplaceLineEndings("\n").Split('\n');

        string printed = LanguageList.Format(Embedded.Value, BatBuiltinMappings.For(MappingPlatform.Windows, _ => null));

        Assert.HasCount(4, syntaxes);
        Assert.IsTrue(syntaxes.All(syntax => !syntax.Hidden && syntax.FileExtensions.Count == 0));
        Assert.IsFalse(emptyListNames.Any(name => measured.Any(line => line.StartsWith(name + ":", StringComparison.Ordinal))));
        Assert.IsFalse(emptyListNames.Any(name => printed.Contains("\n" + name + ":", StringComparison.Ordinal)));
    }

    [TestMethod]
    public void Format_HomeAndXdgConfigHomeSet_AppendsTheGitGlobsAsBatDoes()
    {
        Dictionary<string, string> environment = new() { ["HOME"] = "/h/me", ["XDG_CONFIG_HOME"] = "X:\\cfg" };

        string[] lines = LanguageList.Format(Embedded.Value, BatBuiltinMappings.For(MappingPlatform.Windows, name => environment.GetValueOrDefault(name))).Split('\n');

        CollectionAssert.Contains(lines, "Git Attributes:attributes,gitattributes,.gitattributes,X:\\cfg/git/attributes,/h/me/.config/git/attributes");
        CollectionAssert.Contains(lines, "Git Config:gitconfig,.gitconfig,.gitmodules,X:\\cfg/git/config,/h/me/.config/git/config");
        CollectionAssert.Contains(lines, "Git Ignore:exclude,gitignore,.gitignore,.gcloudignore,X:\\cfg/git/ignore,/h/me/.config/git/ignore,.?*ignore");
    }

    [TestMethod]
    public void Format_HiddenOrExtensionlessSyntax_IsLeftOut()
    {
        SyntaxCatalogue catalogue = new([Hidden("Secret", "sec"), Syntax("Bare"), Syntax("Shown", "sh")]);

        Assert.AreEqual("Shown:sh\n", LanguageList.Format(catalogue, []));
    }

    [TestMethod]
    public void Format_SortsByUpperCasedNameKeepingTheSetOrderForTies()
    {
        SyntaxCatalogue catalogue = new([Syntax("beta", "b1"), Syntax("Alpha", "a"), Syntax("BETA", "b2")]);

        Assert.AreEqual("Alpha:a\nbeta:b1\nBETA:b2\n", LanguageList.Format(catalogue, []));
    }

    [TestMethod]
    public void Format_ExtensionALaterSyntaxClaims_IsListedOnlyUnderTheLaterSyntax()
    {
        SyntaxCatalogue catalogue = new([Syntax("Old", "js", "htc"), Syntax("New", "js")]);

        Assert.AreEqual("New:js\nOld:htc\n", LanguageList.Format(catalogue, []));
    }

    [TestMethod]
    public void Format_DottedOrFileNameEntries_AreAlwaysKept()
    {
        SyntaxCatalogue catalogue = new([Syntax("First", ".rc", "a.txt", "dir/b.c"), Syntax("Second", ".rc", "a.txt", "dir/b.c")]);

        Assert.AreEqual("First:.rc,a.txt,dir/b.c\nSecond:.rc,a.txt,dir/b.c\n", LanguageList.Format(catalogue, []));
    }

    [TestMethod]
    public void Format_ExtensionAMapToRuleSendsElsewhere_IsDroppedAndTheGlobListedUnderTheTarget()
    {
        SyntaxCatalogue catalogue = new([Syntax("C", "c", "h"), Syntax("C++", "cpp", "c++")]);
        SyntaxMappingRule[] rules = [new("*.h", SyntaxMappingTargetKind.MapTo, "C++", caseSensitive: false)];

        Assert.AreEqual("C:c\nC++:cpp,c++,*.h\n", LanguageList.Format(catalogue, rules));
    }

    [TestMethod]
    public void Format_MapToRuleNamingNoSyntax_DropsTheExtension()
    {
        SyntaxCatalogue catalogue = new([Syntax("Text", "t", "u")]);
        SyntaxMappingRule[] rules = [new("*.u", SyntaxMappingTargetKind.MapTo, "Missing", caseSensitive: false)];

        Assert.AreEqual("Text:t\n", LanguageList.Format(catalogue, rules));
    }

    [TestMethod]
    public void Format_MapToUnknownRule_DropsTheExtension()
    {
        SyntaxCatalogue catalogue = new([Syntax("Build", "build", "b")]);
        SyntaxMappingRule[] rules = [new("test.build", SyntaxMappingTargetKind.MapToUnknown, null, caseSensitive: false)];

        Assert.AreEqual("Build:b\n", LanguageList.Format(catalogue, rules));
    }

    [TestMethod]
    public void Format_MapExtensionToUnknownRule_KeepsOnlyAWholeFileNameMatch()
    {
        SyntaxCatalogue catalogue = new([Syntax("Conf", "conf"), Syntax("Whole", "test.conf")]);
        SyntaxMappingRule[] unset = [new("*.conf", SyntaxMappingTargetKind.MapExtensionToUnknown, null, caseSensitive: false)];

        Assert.AreEqual("Conf:\nWhole:test.conf\n", LanguageList.Format(catalogue, unset));
        Assert.AreEqual("Conf:\n", LanguageList.Format(new SyntaxCatalogue([Syntax("Conf", "conf")]), unset));
    }

    [TestMethod]
    public void Format_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => LanguageList.Format(null!, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => LanguageList.Format(Embedded.Value, null!));
    }

    [TestMethod]
    public void Format_RuleOfAnotherKindNamingTheSyntax_AddsNoGlob()
    {
        SyntaxCatalogue catalogue = new([Syntax("Text", "t")]);
        SyntaxMappingRule[] rules = [new("*.x", SyntaxMappingTargetKind.MapToUnknown, "Text", caseSensitive: false)];

        Assert.AreEqual("Text:t\n", LanguageList.Format(catalogue, rules));
    }

    private static SyntaxDefinition Syntax(string name, params string[] extensions) => SyntaxCatalogueTests.Syntax(name, extensions);

    private static SyntaxDefinition Hidden(string name, params string[] extensions) => Syntax(name, extensions) with { Hidden = true };
}
