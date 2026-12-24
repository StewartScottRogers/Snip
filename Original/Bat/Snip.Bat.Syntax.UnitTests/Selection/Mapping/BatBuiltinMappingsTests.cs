namespace Snip.Bat.Syntax.Selection.Mapping;

[TestClass]
public sealed class BatBuiltinMappingsTests
{
    [TestMethod]
    [DataRow(MappingPlatform.Windows, BatRuleFileTexts.Windows)]
    [DataRow(MappingPlatform.Linux, BatRuleFileTexts.Linux)]
    [DataRow(MappingPlatform.MacOS, BatRuleFileTexts.MacOS)]
    public void For_EachPlatform_GivesTheRulesOfBatsFilesInTheirMergedOrder(MappingPlatform platform, string ruleFiles)
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(platform, name => $"${{{name}}}");

        string expected = ruleFiles.ReplaceLineEndings("\n").Replace(" (case-sensitive)", string.Empty, StringComparison.Ordinal);
        Assert.AreEqual(expected, string.Join('\n', rules.Select(rule => $"{rule.SyntaxName ?? $"MappingTarget::{rule.Kind}"}: {rule.Glob}")));
    }

    [TestMethod]
    [DataRow(MappingPlatform.Windows, 51)]
    [DataRow(MappingPlatform.Linux, 120)]
    [DataRow(MappingPlatform.MacOS, 87)]
    public void For_NoEnvironmentVariables_LeavesOutTheRulesThatNeedThem(MappingPlatform platform, int count)
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(platform, _ => null);

        Assert.HasCount(count, rules);
        Assert.IsFalse(rules.Any(rule => rule.Glob.Contains("git/", StringComparison.Ordinal)));
        Assert.AreEqual("httpd.conf", rules[0].Glob);
        Assert.AreEqual("*.xonshrc", rules[^1].Glob);
    }

    [TestMethod]
    public void For_HomeSet_SubstitutesItAndKeepsTheOtherVariablesRulesOut()
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(MappingPlatform.Linux, name => name == "HOME" ? "/h" : null);

        CollectionAssert.AreEqual(
            new[] { "/h/.config/containers/**/*.conf", "/h/.config/git/config", "/h/.config/git/ignore", "/h/.config/git/attributes" },
            rules.Where(rule => rule.Glob.StartsWith("/h/", StringComparison.Ordinal)).Select(rule => rule.Glob).ToArray());
        Assert.HasCount(124, rules);
    }

    // Measured with bat 0.27.0 on Linux: the list leaves these rules out, and bat exits 0.
    [TestMethod]
    public void For_VariablesThatMakeAGlobInvalid_LeavesOutTheirRulesAlone()
    {
        Dictionary<string, string> variables = new() { ["HOME"] = "/h[", ["XDG_CONFIG_HOME"] = "/x", ["PARU_CONF"] = "{a" };

        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(MappingPlatform.Linux, variables.GetValueOrDefault);

        CollectionAssert.AreEqual(
            new[] { "/x/containers/**/*.conf", "/x/git/config", "/x/git/ignore", "/x/git/attributes" },
            rules.Where(rule => rule.Glob.StartsWith("/x/", StringComparison.Ordinal)).Select(rule => rule.Glob).ToArray());
        Assert.HasCount(124, rules);
    }

    [TestMethod]
    [DataRow(MappingPlatform.Windows, "/etc/os-release", null)]
    [DataRow(MappingPlatform.Linux, "/etc/os-release", "Bourne Again Shell (bash)")]
    [DataRow(MappingPlatform.MacOS, "/etc/os-release", "Bourne Again Shell (bash)")]
    [DataRow(MappingPlatform.Linux, "/var/run/os-release", null)]
    [DataRow(MappingPlatform.MacOS, "/var/run/os-release", "Bourne Again Shell (bash)")]
    [DataRow(MappingPlatform.Windows, "/w/a.service", null)]
    [DataRow(MappingPlatform.Linux, "/w/a.service", "INI")]
    [DataRow(MappingPlatform.MacOS, "/w/a.service", null)]
    [DataRow(MappingPlatform.Windows, "/w/a.ksh", null)]
    [DataRow(MappingPlatform.Linux, "/w/a.ksh", "Bourne Again Shell (bash)")]
    [DataRow(MappingPlatform.MacOS, "/w/a.ksh", "Bourne Again Shell (bash)")]
    [DataRow(MappingPlatform.Linux, "/etc/kubernetes/admin.conf", "YAML")]
    [DataRow(MappingPlatform.Linux, "/h/.config/containers/a/b.conf", "TOML")]
    [DataRow(MappingPlatform.Linux, "/h/.config/containers/systemd/a.kube", "INI")]
    [DataRow(MappingPlatform.Linux, "/etc/apache2/sites-enabled/a", "Apache Conf")]
    public void For_EachPlatform_MapsItsOwnFiles(MappingPlatform platform, string path, string? syntaxName)
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(platform, name => name == "HOME" ? "/h" : null);

        Assert.AreEqual(syntaxName, rules.FirstOrDefault(rule => rule.Matches(path))?.SyntaxName);
    }

    [TestMethod]
    public void For_Targets_CarryTheirKindsAndCase()
    {
        IReadOnlyList<SyntaxMappingRule> rules = BatBuiltinMappings.For(MappingPlatform.Windows, _ => "");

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
    public void For_NullReader_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => BatBuiltinMappings.For(MappingPlatform.Linux, null!));
    }

    [TestMethod]
    [DataRow(true, false, MappingPlatform.Windows)]
    [DataRow(false, true, MappingPlatform.MacOS)]
    [DataRow(false, false, MappingPlatform.Linux)]
    public void PlatformOf_EachSystem_IsItsOwn(bool windows, bool macOS, MappingPlatform expected)
    {
        Assert.AreEqual(expected, BatBuiltinMappings.PlatformOf(windows, macOS));
    }
}
