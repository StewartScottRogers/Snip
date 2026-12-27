using Snip.Command.Abstractions;
using Snip.Fd.Filters;
using Snip.Fd.Options;

namespace Snip.Fd;

/// <summary>
/// <c>snip find</c> with <c>-s</c>, <c>-i</c>, <c>--regex</c>, <c>-F</c>, <c>--exact</c>, <c>--and</c> and <c>-p</c>. What it prints was
/// measured on fd 10.5.2 on Windows; <c>|</c> in a result stands for the platform's separator.
/// </summary>
[TestClass]
public sealed class FdPatternOptionsTests
{
    private const string OnlyHidden =
        "[fd error]: The pattern(s) seems to only match files with a leading dot, but hidden files are filtered by default. " +
        "Consider adding -H/--hidden to search hidden files as well or adjust your search pattern(s).\n";

    private string root = string.Empty;

    [TestInitialize]
    public void CreateTree()
    {
        root = Directory.CreateTempSubdirectory("snip-fd-patterns-").FullName;
        Directory.CreateDirectory(Path.Join(root, "sub", "Deep"));
        foreach (string name in new[] { "a.b", "axb", "x(y", ".dot", Path.Join("sub", "b.rs"), Path.Join("sub", "Deep", "C.TXT") })
        {
            File.WriteAllText(Path.Join(root, name), "x");
        }
    }

    [TestCleanup]
    public void DeleteTree() => Directory.Delete(root, recursive: true);

    [TestMethod]
    [DataRow("", new[] { "-s", "c.txt" })]
    [DataRow("sub|Deep|C.TXT\n", new[] { "-i", "c.txt" })]
    [DataRow("sub|Deep|C.TXT\n", new[] { "-i", "C.tXT" })]
    [DataRow("a.b\n", new[] { "-F", "a.b" })]
    [DataRow("x(y\n", new[] { "-F", "(" })]
    [DataRow("a.b\naxb\n", new[] { "-g", "--regex", "a.b" })]
    [DataRow("a.b\n", new[] { "--exact", "A.b", "-i" })]
    [DataRow("", new[] { "--exact", "" })]
    [DataRow("a.b\naxb\n", new[] { "a", "--and", "b" })]
    [DataRow("axb\n", new[] { "a", "--and", "b", "--and", "x" })]
    [DataRow("", new[] { "a", "--and", "B" })]
    [DataRow("sub|b.rs\n", new[] { "-p", "sub.b" })]
    [DataRow("sub|b.rs\n", new[] { "-p", "sub.b", "--strip-cwd-prefix" })]
    [DataRow("./sub|b.rs\n", new[] { "-p", "sub.b", "--strip-cwd-prefix=never" })]
    [DataRow("sub|Deep\n", new[] { "-p", "-g", "**/sub/*p" })]
    [DataRow("", new[] { "-p", "^\\.|^sub" })]
    [DataRow("sub|b.rs\n", new[] { "-p", "sub", "-e", "rs" })]
    public void Run_PatternOptions_FindWhatFdFinds(string expected, string[] arguments) =>
        AssertRun(0, expected.Replace('|', Path.DirectorySeparatorChar), string.Empty, [.. arguments, "--format", "{}"]);

    [TestMethod]
    public void Run_FullPath_MatchesTheWholePathFromTheRoot() =>
        AssertRun(0, $"sub{Path.DirectorySeparatorChar}b.rs\n", string.Empty, "-p", "--exact", Path.Join(root, "sub", "b.rs"));

    [TestMethod]
    [DataRow("a/b", new[] { "a/b" })]
    [DataRow("a/b", new[] { "-F", "a/b", "--and", "c/d" })]
    [DataRow("a/b", new[] { "x", "--and", "a/b" })]
    [DataRow("a/b", new[] { "a/b", "--changed-within", "zz" })]
    public void Run_APatternWithASlash_IsRefusedInFdsWords(string named, string[] arguments) => AssertRun(1, string.Empty, PathText(named), arguments);

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public void Run_APatternWithABackslashOnWindows_IsRefusedWhenItNamesADirectory()
    {
        AssertRun(1, string.Empty, PathText("sub\\Deep"), "sub\\Deep");
        AssertRun(0, string.Empty, string.Empty, "sub\\b.rs");
    }

    [TestMethod]
    [DataRow(new[] { "--and", "a/b" })]
    [DataRow(new[] { "-p", "a/b" })]
    [DataRow(new[] { "zzz" })]
    public void DescribePath_NoPatternBesideOrFullPathOrNoPath_IsNull(string[] arguments) =>
        Assert.IsNull(FdPatternRefusals.DescribePath(Parse(arguments), root, isWindows: true));

    [TestMethod]
    public void DescribePath_ABackslashElsewhere_IsNoSeparator() =>
        Assert.IsNull(FdPatternRefusals.DescribePath(Parse("sub\\"), root, isWindows: false));

    [TestMethod]
    [DataRow(new[] { "^\\.dot" })]
    [DataRow(new[] { "x", "--and", "^\\.dot" })]
    [DataRow(new[] { "-g", ".d*" })]
    public void RefuseOnlyHidden_ElsewhereThanWindows_IsFdsError(string[] arguments)
    {
        FormatException exception = Assert.ThrowsExactly<FormatException>(() => FdPatternRefusals.RefuseOnlyHidden(Parse(arguments), isWindows: false));

        Assert.AreEqual(OnlyHidden, $"[fd error]: {exception.Message}\n");
        FdPatternRefusals.RefuseOnlyHidden(Parse(arguments), isWindows: true);
        FdPatternRefusals.RefuseOnlyHidden(Parse([.. arguments, "-H"]), isWindows: false);
    }

    [TestMethod]
    public void RefuseOnlyHidden_AnotherPattern_IsAccepted() => FdPatternRefusals.RefuseOnlyHidden(Parse("dot"), isWindows: false);

    [TestMethod]
    [DataRow("(", "unclosed group", new[] { "[", "--and", "(" })]
    [DataRow("[", "unclosed character class", new[] { "[", "--and", "a" })]
    public void Run_SeveralInvalidPatterns_ReportsThoseOfAndFirst(string named, string reason, string[] arguments) =>
        AssertRun(1, string.Empty, $"[fd error]: regex parse error:\n    {named}\n    ^\nerror: {reason}\n\n{FdRegexErrorText.Note}\n", arguments);

    [TestMethod]
    [DataRow("[", "unclosed character class; missing ']'")]
    [DataRow("[z-a]", "invalid range; 'z' > 'a'")]
    [DataRow("{a", "unclosed alternate group; missing '}' (maybe escape '{' with '[{]'?)")]
    [DataRow("a}", "unopened alternate group; missing '{' (maybe escape '}' with '[}]'?)")]
    public void Run_AnInvalidGlob_IsRefusedInFdsWords(string glob, string reason) =>
        AssertRun(1, string.Empty, $"[fd error]: error parsing glob '{glob}': {reason}\n", "-g", glob);

    [TestMethod]
    public void Run_ThousandsOfPatterns_MustAllMatch()
    {
        string[] many = [.. Enumerable.Repeat(new[] { "--and", "x" }, 5_000).SelectMany(part => part)];

        AssertRun(0, $"axb\nsub{Path.DirectorySeparatorChar}Deep{Path.DirectorySeparatorChar}C.TXT\nx(y\n", string.Empty, many);
        AssertRun(0, "axb\n", string.Empty, [.. many, "a"]);
    }

    private static string PathText(string pattern) =>
        $"[fd error]: The search pattern '{pattern}' contains a path-separation character and will not lead to any search results.\n\n" +
        $"If you want to search for all files inside the '{pattern}' directory, use a match-all pattern:\n\n  fd . '{pattern}'\n\n" +
        $"Instead, if you want your pattern to match the full file path, use:\n\n  fd --full-path '{pattern}'\n";

    private static FdOptions Parse(params string[] arguments) => FdCommandLineParser.Parse(arguments, "fd").Options!;

    private void AssertRun(int exitCode, string expected, string expectedError, params string[] arguments)
    {
        using StringWriter output = new();
        using StringWriter error = new();
        FdSearch search = new(
            new Walk.DiskWalkFileSystem(listsAsRust: true),
            new Ignore.DiskIgnoreFileSystem(),
            NoGlobalIgnoreFiles.Create(),
            FdEntryInspector.ForCurrentPlatform,
            TimeProvider.System,
            _ => null,
            () => false,
            (_, _, _, _) => throw new InvalidOperationException("No command is run here."));

        int actual = new FdCommand(search, () => root).Run(new SnipInvocation(arguments, TextReader.Null, output, error, CancellationToken.None));

        Assert.AreEqual(expectedError, error.ToString());
        Assert.AreEqual(expected, output.ToString());
        Assert.AreEqual(exitCode, actual);
    }
}
