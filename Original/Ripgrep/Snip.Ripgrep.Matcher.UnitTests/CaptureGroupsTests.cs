namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class CaptureGroupsTests
{
    [TestMethod]
    [DataRow("(a)(?:b)(c)", "(a)(?:b)(c)")]
    [DataRow("(a)(?<n>b)(c)", "(?<1>a)(?<n>b)(?<3>c)")]
    [DataRow("(?'n'b)(c)", "(?'n'b)(?<2>c)")]
    [DataRow("(?<n>b)\\([(][^](](?#()(?=(c))(?<=d)", "(?<n>b)\\([(][^](](?#()(?=(?<2>c))(?<=d)")]
    [DataRow("(?<n>b)?(?(1)c|(d))", "(?<n>b)?(?(1)c|(?<2>d))")]
    public void NumberInOpeningOrder_NamedAmongUnnamed_NumbersTheUnnamed(string expression, string expected) =>
        Assert.AreEqual(expected, CaptureGroups.NumberInOpeningOrder(expression));

    [TestMethod]
    [DataRow("(?P<n>a)(?<m>b)", "(?<n>a)(?<m>b)")]
    [DataRow("\\(?P<[(?P<]", "\\(?P<[(?P<]")]
    public void TranslatePythonNames_Opening_LosesItsP(string pattern, string expected) =>
        Assert.AreEqual(expected, CaptureGroups.TranslatePythonNames(pattern));

    [TestMethod]
    [DataRow(1, 1)]
    [DataRow(4, 5)]
    [DataRow(13, 15)]
    public void OffsetBeforeTranslation_CountsEachPRemovedBeforeIt(int offset, int expected) =>
        Assert.AreEqual(expected, CaptureGroups.OffsetBeforeTranslation("(?P<n>a)(?P<m>b)", offset));
}
