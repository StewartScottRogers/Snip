namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class ClassSubtractionTests
{
    [TestMethod]
    [DataRow("\\W", "[\\W-[\\r]]")]
    [DataRow("[^a]", "[^a-[\\r]]")]
    [DataRow("[^\\]]", "[^\\]-[\\r]]")]
    [DataRow("[^\\[]", "[^\\[-[\\r]]")]
    [DataRow("[\\S-[a-c]]", "[\\S-[a-c\\r]]")]
    public void LeaveOut_Class_SubtractsTheCharactersOnce(string text, string expected) =>
        Assert.AreEqual(expected, ClassSubtraction.LeaveOut(text, "\\r"));
}
