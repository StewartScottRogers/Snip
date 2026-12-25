namespace Snip.Fd.Output;

/// <summary>
/// Pins how fd 10.5.2 read each --format template, measured on 2026-12-16 with
/// <c>fd --format &lt;template&gt; main</c>, which found src\main.rs on Windows.
/// </summary>
[TestClass]
public sealed class FdFormatTemplateTests
{
    [TestMethod]
    [DataRow("{}", "src\\main.rs")]
    [DataRow("", "")]
    [DataRow("{}}", "{}")]
    [DataRow("a{}}", "a{}")]
    [DataRow("}}", "}")]
    [DataRow("{{}}", "{}")]
    [DataRow("{/}}", "{/}")]
    [DataRow("}", "}")]
    [DataRow("{", "{")]
    [DataRow("{{}", "{}")]
    [DataRow("{ {}", "{ src\\main.rs")]
    [DataRow("x}y{}", "x}ysrc\\main.rs")]
    [DataRow("{x}{}", "{x}src\\main.rs")]
    [DataRow("{x}", "{x}")]
    [DataRow("a}b", "a}b")]
    [DataRow("{/}{", "main.rs{")]
    [DataRow("{}{", "src\\main.rs{")]
    [DataRow("{.}x{/.}", "src\\mainxmain")]
    [DataRow("{{{}}}", "{{}}")]
    [DataRow("{}}}", "{}}")]
    [DataRow("{/}}}", "{/}}")]
    [DataRow("{}}x{}", "{}xsrc\\main.rs")]
    [DataRow("{a{}", "{asrc\\main.rs")]
    [DataRow("{{}}{}", "{}src\\main.rs")]
    [DataRow("{//}{/.}{.}", "srcmainsrc\\main")]
    public void Render_MeasuredTemplate_PrintsWhatFdPrinted(string template, string expected)
    {
        FdFormatTemplate parsed = FdFormatTemplate.Parse(template);

        string rendered = parsed.Render("src\\main.rs", '\\', null);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    public void Parse_TextAroundPlaceholder_GivesTextPlaceholderTextFragments()
    {
        FdFormatTemplate parsed = FdFormatTemplate.Parse("a{/}b");

        FdFormatFragment[] expected =
        [
            new(FdFormatToken.Text, "a"),
            new(FdFormatToken.Basename, string.Empty),
            new(FdFormatToken.Text, "b"),
        ];
        CollectionAssert.AreEqual(expected, parsed.Fragments.ToArray());
    }

    [TestMethod]
    public void Render_PathSeparator_LeavesLiteralTextAlone()
    {
        FdFormatTemplate parsed = FdFormatTemplate.Parse("\\{}");

        string rendered = parsed.Render("src\\main.rs", '\\', "/");

        Assert.AreEqual("\\src/main.rs", rendered);
    }

    [TestMethod]
    [DataRow("+", ".+sub+b.rs|.+sub|sub+b|b.rs|b")]
    [DataRow("", ".subb.rs|.sub|subb|b.rs|b")]
    [DataRow(null, "./sub\\b.rs|./sub|sub\\b|b.rs|b")]
    public void Render_PathSeparator_ReplacesEverySeparatorInEachPlaceholder(string? separator, string expected)
    {
        FdFormatTemplate parsed = FdFormatTemplate.Parse("{}|{//}|{.}|{/}|{/.}");

        Assert.AreEqual(expected, parsed.Render("./sub\\b.rs", '\\', separator));
    }

    [TestMethod]
    public void Render_NameThatHoldsPlaceholders_PrintsItAsItIs()
    {
        FdFormatTemplate parsed = FdFormatTemplate.Parse("{}{/}");

        Assert.AreEqual("d/{}{{{.}.txt{}{{{.}.txt", parsed.Render("d/{}{{{.}.txt", '/', null));
    }

    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = false)]
    public void Parse_MillionsOfOpenBracesBeforeOneThatCloses_EndsInTimeThatGrowsWithTheLength()
    {
        string template = string.Concat(Enumerable.Repeat("{ ", 2_000_000)) + "}";

        FdFormatTemplate parsed = FdFormatTemplate.Parse(template);

        Assert.AreEqual(template, parsed.Render("a", '/', null));
    }
}
