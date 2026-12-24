using Snip.Globset;

namespace Snip.Ripgrep.Options.FileTypes;

[TestClass]
public sealed class FileTypeTableTests
{
    private const string InvalidDefinition = "invalid definition (format is type:glob, e.g., html:*.html)";

    [TestMethod]
    public void FormatTypeList_WithBuiltInTypes_MatchesRgTypeListByteForByte()
    {
        string expected = File.ReadAllText(Path.Join(AppContext.BaseDirectory, "FileTypes", "RgTypeList.txt")).Replace("\r\n", "\n", StringComparison.Ordinal);

        string listing = new FileTypeTable().FormatTypeList();

        Assert.AreEqual(expected, listing);
        Assert.AreEqual(231, listing.Split('\n', StringSplitOptions.RemoveEmptyEntries).Length);
        Assert.StartsWith("ada: *.adb, *.ads\n", listing);
    }

    [TestMethod]
    public void FormatTypeList_AfterAddingGlobs_SortsGlobsAndKeepsDuplicates()
    {
        FileTypeTable table = new();
        table.Add("zzz:*.b");
        table.Add("zzz:*.a");
        table.Add("zzz:*.a");

        Assert.EndsWith("zzz: *.a, *.a, *.b\n", table.FormatTypeList());
    }

    [TestMethod]
    public void FormatTypeList_AfterClear_LeavesTheTypeOut()
    {
        FileTypeTable table = new();
        table.Clear("ada");

        Assert.StartsWith("agda: ", table.FormatTypeList());
    }

    [TestMethod]
    public void Add_Include_CopiesTheGlobsTheIncludedTypesHaveNow()
    {
        FileTypeTable table = new();
        table.Add("foo:include:rust,c");
        table.Add("rust:*.zz");

        string listing = table.FormatTypeList();

        Assert.Contains("\nfoo: *.[chH], *.[chH].in, *.cats, *.rs\n", listing);
        Assert.Contains("\nrust: *.rs, *.zz\n", listing);
    }

    [TestMethod]
    public void Add_IncludeOfItself_DoublesItsGlobs()
    {
        FileTypeTable table = new();
        table.Add("foo:*.foo");
        table.Add("foo:include:foo");

        Assert.EndsWith("foo: *.foo, *.foo\n", table.FormatTypeList().Split("\nfortran")[0] + "\n");
    }

    [TestMethod]
    [DataRow("foo")]
    [DataRow("f-o:*.x")]
    [DataRow("Foo_1:*.x")]
    [DataRow("all:*.x")]
    [DataRow(":*.x")]
    [DataRow("foo:")]
    [DataRow("foo:bar:baz")]
    [DataRow("foo:include:")]
    [DataRow("foo:include:nosuch")]
    [DataRow("foo:include:rust,nosuch")]
    [DataRow(":include:rust")]
    [DataRow("a:b:c:d")]
    public void Add_InvalidDefinition_ThrowsRgsInvalidDefinitionText(string definition)
    {
        FileTypeTable table = new();

        FileTypeException error = Assert.ThrowsExactly<FileTypeException>(() => table.Add(definition));

        Assert.AreEqual(InvalidDefinition, error.Message);
    }

    [TestMethod]
    [DataRow("fé")]
    [DataRow("foo1")]
    [DataRow("123")]
    public void Add_NameOfUnicodeLettersAndNumbers_IsAccepted(string name)
    {
        FileTypeTable table = new();
        table.Add(name + ":*.foo");
        table.Select(name);

        Assert.AreEqual(FileTypeVerdict.Selected, table.Build().Judge("c.foo", isDirectory: false));
    }

    [TestMethod]
    public void Build_UnknownSelectedType_ThrowsRgsUnrecognizedText()
    {
        FileTypeTable table = new();
        table.Select("nosuchtype");

        FileTypeException error = Assert.ThrowsExactly<FileTypeException>(() => table.Build());

        Assert.AreEqual("unrecognized file type: nosuchtype", error.Message);
    }

    [TestMethod]
    public void Build_UnknownNegatedType_ThrowsRgsUnrecognizedText()
    {
        FileTypeTable table = new();
        table.Negate("nosuchtype");

        Assert.AreEqual("unrecognized file type: nosuchtype", Assert.ThrowsExactly<FileTypeException>(() => table.Build()).Message);
    }

    [TestMethod]
    public void Build_ClearedType_IsUnrecognized()
    {
        FileTypeTable table = new();
        table.Clear("rust");
        table.Select("rust");

        Assert.AreEqual("unrecognized file type: rust", Assert.ThrowsExactly<FileTypeException>(() => table.Build()).Message);
    }

    [TestMethod]
    public void Clear_UnknownType_ChangesNothing()
    {
        FileTypeTable table = new();
        table.Clear("nosuch");

        Assert.AreEqual(new FileTypeTable().FormatTypeList(), table.FormatTypeList());
    }

    [TestMethod]
    [DataRow("*.[", "error parsing glob '*.[': unclosed character class; missing ']'")]
    [DataRow("[z-a]", "error parsing glob '[z-a]': invalid range; 'z' > 'a'")]
    [DataRow("a}", "error parsing glob 'a}': unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    [DataRow("{a", "error parsing glob '{a': unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    public void Build_SelectedTypeWithBadGlob_ThrowsRgsGlobErrorText(string glob, string expected)
    {
        FileTypeTable table = new();
        table.Add("foo:" + glob);
        table.Select("foo");

        FileTypeException error = Assert.ThrowsExactly<FileTypeException>(() => table.Build());

        Assert.AreEqual(expected, error.Message);
        Assert.IsInstanceOfType<GlobSyntaxException>(error.InnerException);
    }

    [TestMethod]
    public void Build_SelectedTypeWith101NestedGroups_ThrowsRgsNestedTooDeeplyText()
    {
        string glob = new string('{', 101) + "m" + new string('}', 101);
        FileTypeTable table = new();
        table.Add("zz:" + glob);
        table.Select("zz");

        FileTypeException error = Assert.ThrowsExactly<FileTypeException>(() => table.Build());

        Assert.AreEqual($"error parsing glob '{glob}': alternate groups nested too deeply", error.Message);
    }

    [TestMethod]
    public void Build_SelectedTypeWith100NestedGroups_MatchesItsFile()
    {
        FileTypeTable table = new();
        table.Add("zz:" + new string('{', 100) + "m" + new string('}', 100));
        table.Select("zz");

        FileTypeMatcher matcher = table.Build();

        Assert.AreEqual(FileTypeVerdict.Selected, matcher.Judge("m", isDirectory: false));
        Assert.AreEqual(FileTypeVerdict.Rejected, matcher.Judge("n", isDirectory: false));
    }

    [TestMethod]
    public void Build_UnselectedTypeWithBadGlob_DoesNotFail()
    {
        FileTypeTable table = new();
        table.Add("foo:*.[");

        Assert.AreEqual(FileTypeVerdict.NoOpinion, table.Build().Judge("a.rs", isDirectory: false));
    }

    [TestMethod]
    public void Add_NullDefinition_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new FileTypeTable().Add(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new FileTypeTable().Select(null!));
    }

    // rg 16.0.0 --debug shows them in this order, which is not the sorted one of --type-list.
    [TestMethod]
    public void Build_BuiltInType_KeepsRipgrepsOrderOfGlobs()
    {
        FileTypeTable table = new();
        table.Select("md");

        CollectionAssert.AreEqual(new[] { "*.markdown", "*.md", "*.mdown", "*.mdwn", "*.mkd", "*.mkdn", "*.mdx" }, table.Build().FindDecidingType("a.md")!.Globs.ToArray());
    }
}
