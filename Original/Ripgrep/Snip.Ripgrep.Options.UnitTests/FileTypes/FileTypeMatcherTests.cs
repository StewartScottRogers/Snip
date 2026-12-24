namespace Snip.Ripgrep.Options.FileTypes;

[TestClass]
public sealed class FileTypeMatcherTests
{
    private static FileTypeMatcher Build(Action<FileTypeTable> change)
    {
        FileTypeTable table = new();
        change(table);
        return table.Build();
    }

    [TestMethod]
    [DataRow("a.rs", FileTypeVerdict.Selected)]
    [DataRow("sub/e.rs", FileTypeVerdict.Selected)]
    [DataRow("b.c", FileTypeVerdict.Rejected)]
    [DataRow("Makefile", FileTypeVerdict.Rejected)]
    public void Judge_SelectRust_SelectsOnlyRustFiles(string path, FileTypeVerdict expected)
    {
        Assert.AreEqual(expected, Build(table => table.Select("rust")).Judge(path, isDirectory: false));
    }

    [TestMethod]
    [DataRow("a.rs", FileTypeVerdict.Rejected)]
    [DataRow("b.c", FileTypeVerdict.NoOpinion)]
    public void Judge_NegateRust_RejectsOnlyRustFiles(string path, FileTypeVerdict expected)
    {
        Assert.AreEqual(expected, Build(table => table.Negate("rust")).Judge(path, isDirectory: false));
    }

    [TestMethod]
    public void Judge_SelectThenNegateSameType_LastOneWins()
    {
        Assert.AreEqual(FileTypeVerdict.Rejected, Build(table => { table.Select("rust"); table.Negate("rust"); }).Judge("a.rs", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Selected, Build(table => { table.Negate("rust"); table.Select("rust"); }).Judge("a.rs", isDirectory: false));
    }

    [TestMethod]
    public void Judge_TwoSelectedTypes_SelectsEither()
    {
        FileTypeMatcher matcher = Build(table => { table.Select("rust"); table.Select("c"); });

        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("a.rs", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("b.c", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("d.txt", isDirectory: false));
    }

    [TestMethod]
    public void Judge_SelectAll_SelectsEveryKnownTypeOnly()
    {
        FileTypeMatcher matcher = Build(table => table.Select("all"));

        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("Makefile", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("d.txt", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("c.foo", isDirectory: false));
    }

    [TestMethod]
    public void Judge_NegateAll_RejectsEveryKnownType()
    {
        FileTypeMatcher matcher = Build(table => table.Negate("all"));

        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("a.rs", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.NoOpinion, matcher.Judge("c.foo", isDirectory: false));
    }

    [TestMethod]
    public void Judge_AddedGlobOnBuiltInType_ExtendsIt()
    {
        FileTypeMatcher matcher = Build(table => { table.Add("rust:*.foo"); table.Select("rust"); });

        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("c.foo", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("a.rs", isDirectory: false));
    }

    [TestMethod]
    public void Judge_IncludedTypes_SelectsTheirFiles()
    {
        FileTypeMatcher matcher = Build(table => { table.Add("foo:include:rust,c"); table.Select("foo"); });

        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("a.rs", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("b.c", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("d.txt", isDirectory: false));
    }

    [TestMethod]
    public void Judge_GlobWithSeparator_NeverMatchesAFileName()
    {
        FileTypeMatcher matcher = Build(table => { table.Add("foo:sub/*.rs"); table.Select("foo"); });

        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("sub/e.rs", isDirectory: false));
    }

    [TestMethod]
    public void Judge_Directory_HasNoOpinion()
    {
        Assert.AreEqual(FileTypeVerdict.NoOpinion, Build(table => table.Select("rust")).Judge("src.rs", isDirectory: true));
    }

    [TestMethod]
    public void Judge_NoSelections_HasNoOpinion()
    {
        Assert.AreEqual(FileTypeVerdict.NoOpinion, Build(_ => { }).Judge("a.rs", isDirectory: false));
    }

    [TestMethod]
    [DataRow("")]
    [DataRow(".")]
    [DataRow("sub/..")]
    public void Judge_PathWithoutFileName_IsRejectedWhenTypesAreSelected(string path)
    {
        Assert.AreEqual(FileTypeVerdict.Rejected, Build(table => table.Select("rust")).Judge(path, isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.NoOpinion, Build(table => table.Negate("rust")).Judge(path, isDirectory: false));
    }

    [TestMethod]
    public void Judge_TrailingSeparator_MatchesTheLastComponent()
    {
        Assert.AreEqual(FileTypeVerdict.Selected, Build(table => table.Select("rust")).Judge("sub/e.rs/", isDirectory: false));
    }

    [TestMethod]
    public void Judge_NullPath_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => Build(_ => { }).Judge(null!, isDirectory: false));
    }

    [TestMethod]
    public void FindDecidingType_GivesTheLastSelectionThatMatches()
    {
        FileTypeMatcher matcher = Build(table =>
        {
            table.Add("mine:*.rs");
            table.Add("mine:*.b");
            table.Select("mine");
            table.Negate("c");
        });

        FileTypeDefinition? type = matcher.FindDecidingType("sub/a.rs");

        Assert.AreEqual("mine", type!.Name);
        CollectionAssert.AreEqual(new[] { "*.rs", "*.b" }, type.Globs.ToArray());
        Assert.AreEqual("c", matcher.FindDecidingType("a.c")!.Name);
        Assert.IsNull(matcher.FindDecidingType("a.md"));
        Assert.IsNull(matcher.FindDecidingType(".."));
    }
}
