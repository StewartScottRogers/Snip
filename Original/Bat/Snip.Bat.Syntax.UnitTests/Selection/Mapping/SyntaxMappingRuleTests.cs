namespace Snip.Bat.Syntax.Selection.Mapping;

[TestClass]
public sealed class SyntaxMappingRuleTests
{
    [TestMethod]
    [DataRow("*.h", "test.h", true)]
    [DataRow("*.h", "TEST.H", true)]
    [DataRow("*.h", "dir/test.h", true)]
    [DataRow("*.h", "test.hh", false)]
    [DataRow(".?*ignore", ".gitignore", true)]
    [DataRow(".?*ignore", ".ignore", false)]
    [DataRow("**/bat/config", "bat/config", true)]
    [DataRow("**/bat/config", "home/me/bat/config", true)]
    [DataRow("**/bat/config", "home/mebat/config", false)]
    [DataRow("**/.ssh/**/config", "home/.ssh/config", true)]
    [DataRow("**/.ssh/**/config", "home/.ssh/a/b/config", true)]
    [DataRow("**/gcloud/configurations/config_*", "x/gcloud/configurations/config_default", true)]
    [DataRow("**/gcloud/configurations/config_*", "x/gcloud/configurations/config_a/b", false)]
    [DataRow("etc/**", "etc/a/b", true)]
    [DataRow("etc/**", "etcetera", false)]
    [DataRow("a**b", "axxb", true)]
    [DataRow("a/**b", "a/xb", true)]
    [DataRow("a/**b", "a/x/b", false)]
    [DataRow("a+b(c)", "a+b(c)", true)]
    [DataRow("[ab].{c,d}", "b.d", true)]
    public void Matches_CaseInsensitiveGlob_MatchesAsBatsGlobsetDoes(string glob, string path, bool expected)
    {
        SyntaxMappingRule rule = new(glob, SyntaxMappingTargetKind.MapTo, "Any", caseSensitive: false);

        Assert.AreEqual(expected, rule.Matches(path));
    }

    [TestMethod]
    [DataRow(false, "X:\\cfg/git/config", true)]
    [DataRow(false, "X:cfg/git/config", false)]
    [DataRow(true, "X:\\cfg/git/config", false)]
    [DataRow(true, "X:cfg/git/config", true)]
    public void Matches_Backslash_IsLiteralOrEscapesAsAsked(bool backslashEscapes, string path, bool expected)
    {
        SyntaxMappingRule rule = new("X:\\cfg/git/config", SyntaxMappingTargetKind.MapTo, "Any", caseSensitive: false, backslashEscapes);

        Assert.AreEqual(expected, rule.Matches(path));
    }

    [TestMethod]
    public void BackslashEscapesOnThisPlatform_IsOffOnlyWhereABackslashSeparatesFolders()
    {
        Assert.AreEqual(Path.DirectorySeparatorChar != '\\', SyntaxMappingRule.BackslashEscapesOnThisPlatform);
    }

    [TestMethod]
    public void Matches_CaseSensitiveGlob_RefusesAnotherCase()
    {
        SyntaxMappingRule rule = new("BUILD", SyntaxMappingTargetKind.MapTo, "Python", caseSensitive: true);

        Assert.IsTrue(rule.Matches("x/BUILD"));
        Assert.IsFalse(rule.Matches("build"));
    }

    [TestMethod]
    public void Constructor_Arguments_AreKept()
    {
        SyntaxMappingRule rule = new("*.conf", SyntaxMappingTargetKind.MapExtensionToUnknown, null, caseSensitive: false);

        Assert.AreEqual("*.conf", rule.Glob);
        Assert.AreEqual(SyntaxMappingTargetKind.MapExtensionToUnknown, rule.Kind);
        Assert.IsNull(rule.SyntaxName);
    }

    [TestMethod]
    public void NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new SyntaxMappingRule(null!, SyntaxMappingTargetKind.MapTo, "x", caseSensitive: false));
        SyntaxMappingRule rule = new("x", SyntaxMappingTargetKind.MapTo, "x", caseSensitive: false);
        Assert.ThrowsExactly<ArgumentNullException>(() => rule.Matches(null!));
    }
}
