using Snip.Eza.Code.Counting;
using Snip.Eza.Metadata;

namespace Snip.Eza.Code.Walking;

/// <summary>Pins which files <see cref="CodeTreeWalker"/> finds, as measured on eza 0.23.5.</summary>
[TestClass]
public sealed class CodeTreeWalkerTests
{
    [TestMethod]
    public void Walk_Directory_CountsToTheBottomWithoutDotNames()
    {
        using CodeFixture fixture = new CodeFixture()
            .File("a.py").File("sub/deep/c.rs").File(".hid/h.go").File(".dot.js").File("n.txt");

        Assert.AreEqual("Python Rust", Languages(fixture, fixture.Root));
    }

    [TestMethod]
    [DataRow(".hid")]
    [DataRow(".hid/.dot.go")]
    public void Walk_DotNameGiven_IsCounted(string path)
    {
        using CodeFixture fixture = new CodeFixture().File(".hid/h.go").File(".hid/.dot.go");

        Assert.AreEqual("Go", Languages(fixture, fixture.PathOf(path)));
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Walk_IgnoredEntries_AreLeftOutUnlessGivenAsAFile(bool windows)
    {
        using CodeFixture fixture = new CodeFixture().Repository()
            .File(".gitignore", "ign/\nskip.c\n").File("a.py").File("skip.c").File("ign/x.java");

        Assert.AreEqual("Python", Languages(fixture, fixture.Root, windows));
        Assert.AreEqual(string.Empty, Languages(fixture, fixture.PathOf("ign"), windows));
        Assert.AreEqual("C", Languages(fixture, fixture.PathOf("skip.c"), windows));
    }

    // .NET would read the ignore files of the directory named with U+FFFD. On Windows such a name is text, and .NET reads the right ones.
    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    [DataRow(true, "Python")]
    [DataRow(false, "C Python")]
    public void Walk_DirectoryThatIsNotUtf8OffWindows_IsCountedWithoutIgnoreFiles(bool windows, string expected)
    {
        using CodeFixture fixture = new CodeFixture().Repository()
            .File(".gitignore", "skip.c\n").File("d\uDCFF/a.py").File("d\uDCFF/skip.c");

        Assert.AreEqual(expected, Languages(fixture, fixture.PathOf("d\uDCFF"), windows));
    }

    [TestMethod]
    public void Walk_Links_AreNotFollowed()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py").File("link/b.rs").File("c.go");
        fixture.Kinds[fixture.PathOf("link")] = EntryKind.Symlink;
        fixture.Kinds[fixture.PathOf("c.go")] = EntryKind.Symlink;

        Assert.AreEqual("Python", Languages(fixture, fixture.Root));
        Assert.AreEqual(string.Empty, Languages(fixture, fixture.PathOf("link")));
        Assert.AreEqual(string.Empty, Languages(fixture, fixture.PathOf("c.go")));
    }

    [TestMethod]
    public void Walk_UnreadableEntries_ArePassedOver()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py").File("b.rs").File("c.go");
        fixture.Unreadable[fixture.PathOf("b.rs")] = new UnauthorizedAccessException();
        fixture.Unreadable[fixture.PathOf("c.go")] = new IOException();

        Assert.AreEqual("Python", Languages(fixture, fixture.Root));
    }

    [TestMethod]
    public void Walk_DirectoryThatCannotBeListed_IsPassedOver()
    {
        using CodeFixture fixture = new CodeFixture().File("a.py").File("notadirectory");
        fixture.Kinds[fixture.PathOf("notadirectory")] = EntryKind.Directory;

        Assert.AreEqual("Python", Languages(fixture, fixture.Root));
    }

    private static string Languages(CodeFixture fixture, string path, bool windows = false) =>
        string.Join(' ', new CodeTreeWalker(fixture, new CodeFileReader(fixture), fixture.ReadEnvironmentVariable, windows)
            .Walk(path).Select(file => file.Language).Order(StringComparer.Ordinal));
}
