using System.Text;

namespace Snip.Jq.Parser.UnitTests;

[TestClass]
public sealed class JqErrorRendererTests
{
    [TestMethod]
    public void ClipsTheUnderlineAtTheEndOfTheFirstLine()
    {
        string rendered = JqErrorRenderer.Render(Encoding.UTF8.GetBytes("ab\ncd"), new JqSyntaxError("x", 1, 5), "\n");

        Assert.AreEqual("jq: error: x at <top-level>, line 1, column 2:\n    ab\n     ^\n", rendered);
    }

    [TestMethod]
    public void UnderlinesNothingOnAnEmptyLine()
    {
        string rendered = JqErrorRenderer.Render(Encoding.UTF8.GetBytes("a\n\nb"), new JqSyntaxError("x", 2, 2), "\n");

        Assert.AreEqual("jq: error: x at <top-level>, line 2, column 1:\n    \n    \n", rendered);
    }

    [TestMethod]
    public void UnderlinesNothingForASpanThatEndsBeforeItStarts()
    {
        string rendered = JqErrorRenderer.Render(Encoding.UTF8.GetBytes("abc"), new JqSyntaxError("x", 2, 1), "\n");

        Assert.AreEqual("jq: error: x at <top-level>, line 1, column 3:\n    abc\n     \n", rendered);
    }

    [TestMethod]
    public void RejectsAMissingErrorOrNewline()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => JqErrorRenderer.Render([], null!, "\n"));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqErrorRenderer.Render([], new JqSyntaxError("x", 0, 0), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => JqParser.Parse(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqParseResult(null!, null, []));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JqParseResult([], null, null!));
    }
}
