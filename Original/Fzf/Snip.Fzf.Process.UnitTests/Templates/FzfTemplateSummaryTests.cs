namespace Snip.Fzf.Process.Templates;

/// <summary>fzf 0.76.0's <c>hasPreviewFlags</c>, read from <c>src/terminal.go</c>.</summary>
[TestClass]
public sealed class FzfTemplateSummaryTests
{
    [TestMethod]
    [DataRow("echo hi", false, false, false, false)]
    [DataRow("echo \\{+} \\{q}", false, false, false, false)]
    [DataRow("echo {}", true, false, false, false)]
    [DataRow("echo {+1} {*}", true, true, true, false)]
    [DataRow("echo {q:1}", true, false, false, true)]
    [DataRow("echo {fzf:action}", true, false, false, true)]
    public void Of_Template_SummarisesItsUnescapedPlaceholders(string template, bool hasPlaceholder, bool plus, bool asterisk, bool forceUpdate)
    {
        Assert.AreEqual(new FzfTemplateSummary(hasPlaceholder, plus, asterisk, forceUpdate), FzfTemplateSummary.Of(template));
    }

    [TestMethod]
    public void Of_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfTemplateSummary.Of(null!));
    }
}
