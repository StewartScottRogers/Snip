namespace Snip.RustRegex;

[TestClass]
public sealed class PatternExcerptTests
{
    private static readonly string Rule = new string('~', 79) + "\n";

    // Every excerpt was measured with the pinned fd 10.5.2.
    [TestMethod]
    [DataRow("ab(cd", 2, 3, "    ab(cd\n      ^\n")]
    [DataRow("\u00E9(", 1, 2, "    \u00E9(\n     ^\n")]
    [DataRow("(\r", 0, 1, "    (\r\n    ^\n")]
    [DataRow("a\\", 2, 3, "    a\\\n      ^\n")]
    public void Show_PatternOnOneLine_PutsCaretsUnderIt(string pattern, int start, int end, string expected) =>
        Assert.AreEqual(expected, PatternExcerpt.Show(pattern, [start..end]));

    [TestMethod]
    [DataRow("ab\n(", 3, 4, "1: ab\n2: (\n   ^\n", "")]
    [DataRow("(\n", 0, 1, "1: (\n   ^\n", "")]
    [DataRow("[z-a]\n\n", 1, 4, "1: [z-a]\n    ^^^\n2: \n", "")]
    [DataRow("x(\r\ny", 1, 2, "1: x(\n    ^\n2: y\n", "")]
    [DataRow("\u00E9\n\u00E9(?z)", 5, 6, "1: \u00E9\n2: \u00E9(?z)\n      ^\n", "")]
    [DataRow("1\n2\n3\n4\n5\n6\n7\n8\n(\n", 16, 17, " 1: 1\n 2: 2\n 3: 3\n 4: 4\n 5: 5\n 6: 6\n 7: 7\n 8: 8\n 9: (\n    ^\n", "")]
    [DataRow("ab{2,\n1}", 2, 8, "1: ab{2,\n2: 1}\n", "on line 1 (column 3) through line 2 (column 2)\n")]
    [DataRow("a{2\n", 1, 4, "1: a{2\n", "on line 1 (column 2) through line 2 (column 0)\n")]
    public void Show_PatternWithLineFeeds_NumbersItsLinesBetweenRules(string pattern, int start, int end, string lines, string note) =>
        Assert.AreEqual(Rule + lines + Rule + note, PatternExcerpt.Show(pattern, [start..end]));

    [TestMethod]
    public void Show_TwoSpans_MarksEachOnItsLine()
    {
        Assert.AreEqual("    (?P<n>a)(?P<n>b)\n        ^       ^\n", PatternExcerpt.Show("(?P<n>a)(?P<n>b)", [4..5, 12..13]));
        Assert.AreEqual(Rule + "1: (?P<n>a)\n       ^\n2: (?P<n>b)\n       ^\n" + Rule, PatternExcerpt.Show("(?P<n>a)\n(?P<n>b)", [4..5, 13..14]));
        Assert.AreEqual(Rule + "1: (?P<n>a)(?P<n>b)\n       ^       ^\n" + Rule, PatternExcerpt.Show("(?P<n>a)(?P<n>b)\n", [4..5, 12..13]));
    }
}
