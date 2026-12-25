namespace Snip.Ripgrep.Matcher;

[TestClass]
public sealed class LineTerminatorRewriterTests
{
    private const string CrlfStart = "(?:(?<=\\A|[\\r\\n])(?!(?<=\\r)\\n))";
    private const string CrlfEnd = "(?:(?=\\z|[\\r\\n])(?!(?<=\\r)\\n))";

    [TestMethod]
    [DataRow(LineTerminator.LineFeed, "^a$", "^a$")]
    [DataRow(LineTerminator.Nul, "^a$", "\\Aa\\z")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, "^a$", CrlfStart + "a" + CrlfEnd)]
    [DataRow(LineTerminator.LineFeed, "(?-m)^a$", "(?-m)\\Aa\\z")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, "(?-m:^a$)$", "(?-m:\\Aa\\z)" + CrlfEnd)]
    [DataRow(LineTerminator.CarriageReturnLineFeed, "\\Aa\\z", "\\Aa\\z")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, "\\^[$]", "\\^[$]")]
    public void Rewrite_Anchor_SeesTheLineEndUnlessItIsOfTheTextAlone(LineTerminator terminator, string expression, string expected) =>
        Assert.AreEqual(expected, new LineTerminatorRewriter(terminator, isDotAll: false, acrossLines: false).Rewrite(expression));

    [TestMethod]
    [DataRow(LineTerminator.LineFeed, false, "\\s[^a].", "\\s[^a].")]
    [DataRow(LineTerminator.Nul, false, "\\s[^a].", "\\s[^a].")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "\\s[^a].", "[\\s-[\\r\\n]][^a-[\\r\\n]][^\\r\\n]")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "\\S\\w[ab]x\\B", "\\S\\w[ab]x\\B")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, false, "(?s:.)", "(?s:[^\\r\\n])")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, true, "\\s[^a].", "\\s[^a][^\\r\\n]")]
    [DataRow(LineTerminator.CarriageReturnLineFeed, true, "(?s:.).", "(?s:.)[^\\r\\n]")]
    public void Rewrite_WhatCanMatchALineEnd_LeavesItOutUnderCrlf(LineTerminator terminator, bool acrossLines, string expression, string expected) =>
        Assert.AreEqual(expected, new LineTerminatorRewriter(terminator, isDotAll: false, acrossLines).Rewrite(expression));

    [TestMethod]
    public void Rewrite_DotAll_KeepsTheDot() =>
        Assert.AreEqual(".", new LineTerminatorRewriter(LineTerminator.CarriageReturnLineFeed, isDotAll: true, acrossLines: true).Rewrite("."));
}
