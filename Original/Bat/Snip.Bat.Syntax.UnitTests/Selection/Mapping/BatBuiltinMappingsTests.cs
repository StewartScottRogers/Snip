namespace Snip.Bat.Syntax.Selection.Mapping;

[TestClass]
public sealed class BatBuiltinMappingsTests
{
    [TestMethod]
    public void Common_NoEnvironmentVariables_LeavesOutTheGitRulesThatNeedThem()
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.Common(_ => null);

        Assert.HasCount(51, rules);
        Assert.IsFalse(rules.Any(rule => rule.Glob.Contains("git/", StringComparison.Ordinal)));
        Assert.AreEqual("httpd.conf", rules[0].Glob);
        Assert.AreEqual("*.xonshrc", rules[^1].Glob);
    }

    [TestMethod]
    public void Common_HomeSet_SubstitutesItAndKeepsTheXdgRulesOut()
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.Common(name => name == "HOME" ? "/h" : null);

        CollectionAssert.AreEqual(
            new[] { "/h/.config/git/config", "/h/.config/git/ignore", "/h/.config/git/attributes" },
            rules.Where(rule => rule.Glob.Contains("git/", StringComparison.Ordinal)).Select(rule => rule.Glob).ToArray());
    }

    [TestMethod]
    public void Common_Targets_CarryTheirKindsAndCase()
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.Common(_ => "");

        Assert.HasCount(57, rules);
        SyntaxMappingRule conf = rules.Single(rule => rule.Glob == "*.conf");
        Assert.AreEqual(SyntaxMappingTargetKind.MapExtensionToUnknown, conf.Kind);
        Assert.IsNull(conf.SyntaxName);
        SyntaxMappingRule build = rules.Single(rule => rule.Glob == "build");
        Assert.AreEqual(SyntaxMappingTargetKind.MapToUnknown, build.Kind);
        SyntaxMappingRule bazel = rules.Single(rule => rule.Glob == "BUILD");
        Assert.AreEqual("Python", bazel.SyntaxName);
        Assert.IsFalse(bazel.Matches("build"));
    }

    [TestMethod]
    public void Common_NullReader_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BatBuiltinMappings.Common(null!));
    }
}
