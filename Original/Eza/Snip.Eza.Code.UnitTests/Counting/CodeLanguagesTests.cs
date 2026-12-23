namespace Snip.Eza.Code.Counting;

/// <summary>Pins <see cref="CodeLanguages"/> to the names eza 0.23.5 printed in <c>--loc</c>.</summary>
[TestClass]
public sealed class CodeLanguagesTests
{
    [TestMethod]
    [DataRow("a.rs", "Rust")]
    [DataRow("a.PY", "Python")]
    [DataRow("x.C", "C")]
    [DataRow("x.H", "C")]
    [DataRow(".c", "C")]
    [DataRow("a.b.py", "Python")]
    [DataRow("x.d.ts", "TypeScript")]
    [DataRow("x.mm", "Objective-C")]
    [DataRow("x.sass", "SCSS")]
    [DataRow("x.el", "Lisp")]
    [DataRow("x.vim", "Vim script")]
    [DataRow("x.proto", "Protocol Buffers")]
    [DataRow("Dockerfile", "Dockerfile")]
    [DataRow("Containerfile", "Dockerfile")]
    [DataRow("Makefile", "Makefile")]
    [DataRow("makefile", "Makefile")]
    [DataRow("GNUmakefile", "Makefile")]
    [DataRow("CMakeLists.txt", "Makefile")]
    [DataRow("Gemfile", "Ruby")]
    [DataRow("Rakefile", "Ruby")]
    public void Of_RecognisedName_IsEzasLanguage(string fileName, string expected) =>
        Assert.AreEqual(expected, CodeLanguages.Of(fileName)?.Name);

    [TestMethod]
    [DataRow("c")]
    [DataRow("py")]
    [DataRow("a.txt")]
    [DataRow("Makefile.")]
    [DataRow("Makefile.am")]
    [DataRow("MAKEFILE")]
    [DataRow("dockerfile")]
    [DataRow("Dockerfile.dev")]
    [DataRow("x.PY.bak")]
    [DataRow("x.cljc")]
    [DataRow("x.mk")]
    [DataRow("Vagrantfile")]
    [DataRow(".gitignore")]
    public void Of_OtherName_IsNull(string fileName) => Assert.IsNull(CodeLanguages.Of(fileName));

    [TestMethod]
    [DataRow("Makefile.", null)]
    [DataRow("dir.rs/Makefile", "Makefile")]
    [DataRow("dir.rs/", "Rust")]
    [DataRow("dir.rs/.", "Rust")]
    [DataRow("dir.rs/sub/..", "Rust")]
    public void OfPath_Path_IsTheLanguageOfItsLastName(string path, string? expected) =>
        Assert.AreEqual(expected, CodeLanguages.OfPath(path)?.Name);
}
