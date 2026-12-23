using Snip.Eza.Metadata;

namespace Snip.Eza.Code.Counting;

/// <summary>Pins which files <see cref="CodeFileReader"/> counts.</summary>
[TestClass]
public sealed class CodeFileReaderTests
{
    [TestMethod]
    public void Count_SourceFile_IsItsLanguageAndLines()
    {
        using CodeFixture fixture = new CodeFixture().File("a.rs", "x\n// y\n");

        CountedFile? counted = new CodeFileReader(fixture).Count(fixture.PathOf("a.rs"));

        Assert.AreEqual(new CountedFile("Rust", new CodeLineCounts(1, 1, 0)), counted);
    }

    [TestMethod]
    public void Count_SameFileAgain_DoesNotReadItAgain()
    {
        using CodeFixture fixture = new CodeFixture().File("a.rs");
        CodeFileReader reader = new(fixture);
        CountedFile? first = reader.Count(fixture.PathOf("a.rs"));

        fixture.File("a.rs", "x\ny\n");

        Assert.AreEqual(first, reader.Count(fixture.PathOf("a.rs")));
    }

    [TestMethod]
    public void Count_UnrecognisedName_IsNull()
    {
        using CodeFixture fixture = new CodeFixture().File("a.txt");

        Assert.IsNull(new CodeFileReader(fixture).Count(fixture.PathOf("a.txt")));
    }

    [TestMethod]
    [DataRow(EntryKind.Symlink)]
    [DataRow(EntryKind.Pipe)]
    [DataRow(EntryKind.Directory)]
    public void Count_AnythingButARegularFile_IsNull(EntryKind kind)
    {
        using CodeFixture fixture = new CodeFixture().File("a.rs");
        fixture.Kinds[fixture.PathOf("a.rs")] = kind;

        Assert.IsNull(new CodeFileReader(fixture).Count(fixture.PathOf("a.rs")));
    }

    [TestMethod]
    public void Count_FileThatIsNotUtf8_IsNull()
    {
        using CodeFixture fixture = new CodeFixture().File("a.c");
        System.IO.File.WriteAllBytes(fixture.PathOf("a.c"), [0x61, 0x0A, 0xFF, 0xFE]);

        Assert.IsNull(new CodeFileReader(fixture).Count(fixture.PathOf("a.c")));
    }

    [TestMethod]
    public void Count_UnreadableFile_IsNull()
    {
        using CodeFixture fixture = new CodeFixture().File("a.rs").File("b.rs");
        fixture.Unreadable[fixture.PathOf("a.rs")] = new UnauthorizedAccessException();
        fixture.Unreadable[fixture.PathOf("b.rs")] = new IOException();
        CodeFileReader reader = new(fixture);

        Assert.IsNull(reader.Count(fixture.PathOf("a.rs")));
        Assert.IsNull(reader.Count(fixture.PathOf("b.rs")));
    }
}
