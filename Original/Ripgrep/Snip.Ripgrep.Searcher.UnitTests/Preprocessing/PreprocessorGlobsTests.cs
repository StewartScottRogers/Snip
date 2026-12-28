using Snip.Globset;
using Snip.SideEffects;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>Every expectation was measured on rg 16.0.0, on files with these names and a <c>--pre</c> program that marks its output.</summary>
[TestClass]
public sealed class PreprocessorGlobsTests
{
    private static PreprocessorGlobs Parse(params string[] values) => new(values, Path.GetTempPath(), isWindows: false);

    [TestMethod]
    [DataRow("#n", "n", true, DisplayName = "a comment adds no glob, so every file is selected")]
    [DataRow("#n", "d/m", true, DisplayName = "a comment adds no glob, in a directory too")]
    [DataRow("#[", "n", true, DisplayName = "a comment is not parsed")]
    [DataRow("\\#n", "#n", true)]
    [DataRow("\\#n", "n", false)]
    [DataRow(" #n", "n", false, DisplayName = "a # after a space starts no comment")]
    [DataRow("!#n", "#n", false, DisplayName = "a # after ! starts no comment")]
    [DataRow("!#n", "n", true)]
    [DataRow("\\!n", "!n", true)]
    [DataRow("\\!n", "n", false)]
    [DataRow("!!n", "!n", false)]
    [DataRow("!!n", "n", true)]
    [DataRow("n ", "n", true, DisplayName = "a trailing space is dropped")]
    [DataRow("n ", "d/m", false)]
    [DataRow("n   ", "n", true, DisplayName = "all trailing spaces are dropped")]
    [DataRow("!n ", "n", false)]
    [DataRow("!n ", "d/m", true)]
    [DataRow("n\\ ", "n ", true, DisplayName = "an escaped trailing space is kept")]
    [DataRow("n\\ ", "n", false)]
    [DataRow("n\\  ", "n ", true, DisplayName = "only the escaped trailing space is kept")]
    [DataRow("n\\\\ ", "n ", false, DisplayName = "an escaped backslash does not escape the space")]
    [DataRow(" n", "n", false, DisplayName = "a leading space is kept")]
    [DataRow("n\t", "n", false, DisplayName = "a trailing tab is kept")]
    [DataRow("n\t", "n\t", true, DisplayName = "a trailing tab is matched")]
    [DataRow("n \t", "n", false)]
    [DataRow("n\t ", "n\t", true)]
    [DataRow("n\u00a0", "n", false, DisplayName = "a trailing no-break space is kept")]
    [DataRow("", "n", true)]
    [DataRow("  ", "n", true)]
    [DataRow("!", "n", true)]
    [DataRow("! ", "n", true)]
    [DataRow("/ ", "n", true)]
    [DataRow("/n", "n", true)]
    [DataRow("/m", "d/m", false)]
    [DataRow("/d/m", "d/m", true)]
    [DataRow("n/", "n", false, DisplayName = "a trailing slash matches only directories")]
    [DataRow("d/", "d/m", false, DisplayName = "a directory's glob does not reach the files in it")]
    [DataRow("d", "d/m", false)]
    [DataRow("**", "d/m", true)]
    [DataRow("**/m", "d/m", true)]
    [DataRow("d/**", "d/m", true)]
    [DataRow("d/**", "n", false)]
    [DataRow("{a,b}", "b", true)]
    [DataRow("{a,b}", "n", false)]
    [DataRow("M", "d/m", false, DisplayName = "case counts")]
    public void Selects_OneValue_DecidesAsRgDoes(string value, string path, bool expected) =>
        Assert.AreEqual(expected, Parse(value).Selects(path));

    [TestMethod]
    [DataRow("**\\", "d/m", true)]
    [DataRow("!**\\", "d/m", false)]
    [DataRow("**\\m", "d/m", true)]
    [DataRow("**\\m", "n", false)]
    public void Selects_BackslashAfterDoubleStarOnWindows_ReadsItAsASlash(string value, string path, bool expected) =>
        Assert.AreEqual(expected, new PreprocessorGlobs([value], Path.GetTempPath(), isWindows: true).Selects(path));

    [TestMethod]
    [DataRow(new[] { "n", "!n" }, "n", false)]
    [DataRow(new[] { "n", "!n" }, "d/m", false)]
    [DataRow(new[] { "!n", "n" }, "n", true)]
    [DataRow(new[] { "!n", "n" }, "d/m", false)]
    [DataRow(new[] { "n", "!n", "n" }, "n", true)]
    [DataRow(new[] { "n", "#d" }, "d/m", false)]
    [DataRow(new[] { "!n", "#d" }, "n", false)]
    [DataRow(new[] { "!n", "#d" }, "d/m", true)]
    [DataRow(new[] { "n", "!" }, "d/m", false)]
    [DataRow(new[] { "!n", "!" }, "d/m", true)]
    public void Selects_SeveralValues_TheLastThatMatchesDecides(string[] values, string path, bool expected) =>
        Assert.AreEqual(expected, Parse(values).Selects(path));

    [TestMethod]
    [DataRow("[", "[", GlobSyntaxError.UnclosedClass)]
    [DataRow("![", "![", GlobSyntaxError.UnclosedClass)]
    [DataRow("a[", "a[", GlobSyntaxError.UnclosedClass)]
    [DataRow("![/", "![/", GlobSyntaxError.UnclosedClass)]
    [DataRow("[!", "[!", GlobSyntaxError.UnclosedClass)]
    [DataRow("![ ", "![", GlobSyntaxError.UnclosedClass)]
    [DataRow("[\t", "[\t", GlobSyntaxError.UnclosedClass)]
    [DataRow("![z-a]", "![z-a]", GlobSyntaxError.InvalidRange)]
    [DataRow("!{a", "!{a", GlobSyntaxError.UnclosedAlternates)]
    [DataRow("a}", "a}", GlobSyntaxError.UnopenedAlternates)]
    [DataRow("!a\\", "!a\\", GlobSyntaxError.DanglingEscape)]
    public void Constructor_InvalidValue_NamesItWithItsExclamationMark(string value, string named, GlobSyntaxError expected)
    {
        GlobSyntaxException error = Assert.ThrowsExactly<GlobSyntaxException>(() => Parse(value));

        Assert.AreEqual(named, error.Pattern);
        Assert.AreEqual(expected, error.Error);
    }

    [TestMethod]
    [DataRow(new[] { "n", "[", "{a" }, "[")]
    [DataRow(new[] { "n", "{a", "[" }, "{a")]
    [DataRow(new[] { "[", "n" }, "[")]
    [DataRow(new[] { "#[", "![" }, "![")]
    public void Constructor_SeveralInvalidValues_NamesTheFirst(string[] values, string named) =>
        Assert.AreEqual(named, Assert.ThrowsExactly<GlobSyntaxException>(() => Parse(values)).Pattern);

    [TestMethod]
    public void Open_FileACommentLeavesSelectedWhereProgramsAreRefused_StartsNothing()
    {
        PreprocessedInputOpener opener = new(
            new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = ["#n"] },
            new ExecutableResolver(isWindows: false, searchPath: null, isFile: _ => false),
            new SystemChildProcessStarter(),
            _ => Stream.Null);
        using SideEffectRefusalScope scope = SideEffectGate.StartRefusing();

        Assert.ThrowsExactly<SideEffectRefusedException>(() => opener.Open("n"));
        Assert.AreEqual("running 'pre' is not allowed here", scope.FirstRefusal);
    }

    [TestMethod]
    public void OpenerConstructor_InvalidValueAmongValidOnes_StartsNothing()
    {
        FakeChildProcessStarter starter = new();

        Assert.ThrowsExactly<GlobSyntaxException>(() => new PreprocessedInputOpener(
            new PreprocessingOptions { Preprocessor = "pre", PreprocessorGlobs = ["n", "!["] },
            new ExecutableResolver(isWindows: false, searchPath: null, isFile: _ => false),
            starter,
            _ => Stream.Null));
        Assert.IsEmpty(starter.Started);
    }
}
