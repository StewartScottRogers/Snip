using Snip.Globset;

namespace Snip.Ripgrep.Selecting;

/// <summary>Expected texts were measured on rg 16.0.0, or read from <c>crates/ignore/src/gitignore.rs</c> where no path can match the line.</summary>
[TestClass]
public sealed class MatchTextTests
{
    [TestMethod]
    [DataRow("a", "**/a", false)]
    [DataRow("/a", "a", false)]
    [DataRow("a/b", "a/b", false)]
    [DataRow("a/", "**/a", true)]
    [DataRow("a\\/", "**/a", true)]
    [DataRow("**", "**", false)]
    [DataRow("**/f", "**/f", false)]
    [DataRow("g/**", "g/**/*", false)]
    [DataRow("\\#a", "**/#a", false)]
    [DataRow("\\!b", "**/!b", false)]
    [DataRow("[x", "**/[x", false)]
    public void ForIgnoreFile_ShowsTheGlobRipgrepMakes(string pattern, string actual, bool isOnlyDirectory)
    {
        GitignoreGlob glob = GitignoreGlob.Parse(pattern, rules: GlobRules.Ripgrep16);

        string escaped = pattern.Replace("\\", "\\\\", StringComparison.Ordinal);
        Assert.AreEqual(
            $"Gitignore(Glob {{ from: Some(\"f\"), original: \"{escaped}\", actual: \"{actual}\", is_whitelist: false, is_only_dir: {(isOnlyDirectory ? "true" : "false")} }})",
            MatchText.ForIgnoreFile(glob, isWhitelist: false, "f"));
    }

    [TestMethod]
    public void ForIgnoreFile_EscapedHashAfterANegation_KeepsItsBackslash() =>
        StringAssert.Contains(
            MatchText.ForIgnoreFile(GitignoreGlob.Parse("\\#a", rules: GlobRules.Ripgrep16), isWhitelist: true, "f"),
            "original: \"!\\\\#a\", actual: \"**/\\\\#a\", is_whitelist: true");

    [TestMethod]
    public void ForIgnoreFile_ControlCharacters_AreEscaped() =>
        StringAssert.Contains(
            MatchText.ForIgnoreFile(GitignoreGlob.Parse("\u001b[31m", rules: GlobRules.Ripgrep16), isWhitelist: false, "d\n/.ignore"),
            "from: Some(\"d\\n/.ignore\"), original: \"\\u{1b}[31m\"");
}
