namespace Snip.Fd.Exec;

[TestClass]
public sealed class FdArgumentTemplateTests
{
    private static readonly FdPlaceholderExpander Expander = new(FdPathSyntax.Unix, null);

    [TestMethod]
    [DataRow("[{}]", "[./a/b.c]")]
    [DataRow("{/}", "b.c")]
    [DataRow("{//}", "./a")]
    [DataRow("{.}", "a/b")]
    [DataRow("{/.}", "b")]
    [DataRow("pre{}post{/}", "pre./a/b.cpostb.c")]
    [DataRow("a{{}}b", "a{}b")]
    [DataRow("{}}", "{}")]
    [DataRow("a{/}}b", "a{/}b")]
    [DataRow("{}}}", "{}}")]
    [DataRow("{{{}}}", "{{}}")]
    [DataRow("{/{}", "{/./a/b.c")]
    [DataRow("{x}", "{x}")]
    [DataRow("{", "{")]
    [DataRow("}", "}")]
    [DataRow("", "")]
    public void Render_Argument_ExpandsPlaceholdersAndEscapes(string argument, string expected)
    {
        FdArgumentTemplate template = FdArgumentTemplate.Parse(argument);

        string rendered = template.Render("./a/b.c", Expander);

        Assert.AreEqual(expected, rendered);
    }

    [TestMethod]
    [DataRow("pre{}post{/}", 2)]
    [DataRow("a{{}}b", 0)]
    [DataRow("{}}", 0)]
    [DataRow("{/.}", 1)]
    public void PlaceholderCount_Argument_CountsOnlyPlaceholders(string argument, int expected)
    {
        FdArgumentTemplate template = FdArgumentTemplate.Parse(argument);

        Assert.AreEqual(expected, template.PlaceholderCount);
    }

    [TestMethod]
    public void Parse_LiteralThenPlaceholder_GivesTwoSegments()
    {
        FdArgumentTemplate template = FdArgumentTemplate.Parse("x{}");

        CollectionAssert.AreEqual(
            new[] { new FdTemplateSegment("x", null), new FdTemplateSegment(string.Empty, FdPlaceholder.Path) },
            template.Segments.ToArray());
    }

    [TestMethod]
    public void Parse_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdArgumentTemplate.Parse(null!));
    }

    [TestMethod]
    public void Render_NullExpander_Throws()
    {
        FdArgumentTemplate template = FdArgumentTemplate.Parse("{}");

        Assert.ThrowsExactly<ArgumentNullException>(() => template.Render("a", null!));
    }
}
