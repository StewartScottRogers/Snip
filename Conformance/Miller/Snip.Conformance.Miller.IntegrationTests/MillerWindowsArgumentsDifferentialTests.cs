using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares what <c>snip data</c> and the pinned mlr.exe 6.24.0 make of wildcards and single quotes in their arguments: exit code, standard output,
/// standard error and what every file holds afterwards. Each case says itself whether <c>MSYSTEM</c> is set, whichever shell started the tests.
/// </summary>
[TestClass]
[TestCategory("Integration")]
[OSCondition(OperatingSystems.Windows)]
public sealed class MillerWindowsArgumentsDifferentialTests
{
    private const string ShowFile = "$f=FILENAME";

    private static readonly Dictionary<string, string?> OutsideMsys = new() { ["MSYSTEM"] = null };

    private static readonly Dictionary<string, string?> InsideMsys = new() { ["MSYSTEM"] = "UCRT64" };

    private static readonly FixtureTreeBuilder Files = new FixtureTreeBuilder()
        .AddFile("a.csv", "a,b\n1,2\n")
        .AddFile("b.csv", "a,b\n3,4\n")
        .AddFile("B2.csv", "a,b\n5,6\n")
        .AddFile("C.CSV", "a,b\n7,8\n")
        .AddFile(".hidden.csv", "a,b\n9,10\n")
        .AddFile("with space.csv", "a,b\n11,12\n")
        .AddFile("é.csv", "a,b\n13,14\n")
        .AddFile("日.tsv", "a\tb\n15\t16\n")
        .AddFile("[x].csv", "a,b\n17,18\n")
        .AddFile("it's.csv", "a,b\n19,20\n")
        .AddFile("one/c.csv", "a,b\n21,22\n")
        .AddFile("one/deep/d.csv", "a,b\n23,24\n")
        .AddFile("two/c.csv", "a,b\n25,26\n")
        .AddDirectory("empty");

    // No folders: mlr 6.24.0 itself hangs when it reads a folder after a file.
    private static readonly FixtureTreeBuilder FlatFiles = new FixtureTreeBuilder()
        .AddFile("b.csv", "a,b\n3,4\n")
        .AddFile("a.csv", "a,b\n1,2\n")
        .AddFile(".c", "a,b\n5,6\n");

    private static readonly FixtureTreeBuilder DashFiles = new FixtureTreeBuilder()
        .AddFile("-dash.log", "a=1\n")
        .AddFile("-n", "a=2\n")
        .AddFile("x", "a=3\n");

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("*.csv")]
    [DataRow("?.csv")]
    [DataRow("*??.tsv")]
    [DataRow("??.csv")]
    [DataRow("[ab]*")]
    [DataRow("[^a-z]*.csv")]
    [DataRow("[x].csv")]
    [DataRow("[[]x].csv")]
    [DataRow("[a")]
    [DataRow("*[a")]
    [DataRow("a*[b")]
    [DataRow("[]a]*")]
    [DataRow("[a-]*")]
    [DataRow("a**")]
    [DataRow("*.CSV")]
    [DataRow("A*")]
    [DataRow("with s*")]
    [DataRow("nomatch*")]
    [DataRow("one/*.csv")]
    [DataRow(@"one\*.csv")]
    [DataRow("one//*.csv")]
    [DataRow("./*.csv")]
    [DataRow("one/../*.csv")]
    [DataRow("*/c.csv")]
    [DataRow("*/*/*.csv")]
    [DataRow("[ot]*/?.csv")]
    [DataRow("one*/")]
    [DataRow("empty/*")]
    [DataRow("nodir/*")]
    [DataRow("a.csv/*")]
    [DataRow("..*")]
    [DataRow("a.csv")]
    [DataRow("a:*")]
    [DataRow("/nomatch*")]
    [DataRow("//nomatch*")]
    [DataRow("'*.csv'")]
    [DataRow("\"*.csv\"")]
    public async Task FileName_ExpandsOnlyOutsideMsys_MatchesMlr(string pattern)
    {
        await AssertBothMatchAsync(Files, "--icsv", "--ojson", "--allow-ragged-csv-input", "put", ShowFile, pattern);
        await AssertBothMatchAsync(Files, "--icsv", "--ojson", "cat", pattern, "a.csv");
    }

    [TestMethod]
    [DataRow("*")]
    [DataRow("**")]
    [DataRow("'*'")]
    [DataRow("\"*\"")]
    public async Task LoneStar_ExpandsToEveryFile_MatchesMlr(string pattern) =>
        await AssertBothMatchAsync(FlatFiles, "--icsv", "--ojson", "put", ShowFile, pattern);

    [TestMethod]
    public async Task FileName_SeveralMatches_AreReadInByteOrder()
    {
        string output = Text(await MatchAsync(Files, OutsideMsys, "--icsv", "--onidx", "put", "-q", "print FILENAME", "*.csv"));

        Assert.AreEqual(".hidden.csv\nB2.csv\n[x].csv\na.csv\nb.csv\nit's.csv\nwith space.csv\né.csv\n", output);
    }

    [TestMethod]
    [DataRow("--ifs-regex", "*", "cat", "a.csv")]
    [DataRow("--ifs", "*", "cat", "a.csv")]
    [DataRow("--ifs-regex", "one*", "cat", "a.csv")]
    [DataRow("--icsv", "--ojson", "cat", "then", "h*", "a.csv")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = $a * $b")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c=$a*$b")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = $a / $b * 2")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = $a > 0 ? \"y\" : \"n\"")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$* = mapsum($*, {\"c\": 1})")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = $*[\"a\"]")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = sub($b, \"[0-9]*\", \"x\")")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = $a // 1 * 2")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "*")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "$c = \"it's\"")]
    [DataRow("--icsv", "--ojson", "--from", "a.csv", "put", "'$c = 1'")]
    [DataRow("--icsv", "--ojson", "--from", "?.csv", "cat")]
    [DataRow("--icsv", "--ojson", "--mfrom", "[ab]*.csv", "--", "cat")]
    [DataRow("--icsv", "--ojson", "tee", "*.out", "a.csv")]
    [DataRow("help", "verb", "c*")]
    [DataRow("help", "function", "*")]
    public async Task OtherArgument_ExpandsLikeAFileName_MatchesMlr(params string[] arguments) => await AssertBothMatchAsync(Files, arguments);

    [TestMethod]
    [DataRow("cat", "*")]
    [DataRow("cat", "-*")]
    [DataRow("cat", "x", "-*")]
    [DataRow("put", "*")]
    [DataRow("cat", "[^-]*")]
    [DataRow("cat", "./-*")]
    [DataRow("--ifs-regex", "?", "cat", "x")]
    public async Task MatchThatStartsWithADash_IsReadAsAnOption_MatchesMlr(params string[] arguments) => await AssertBothMatchAsync(DashFiles, arguments);

    [TestMethod]
    [DataRow("--csv", "put", ShowFile, "*.csv")]
    [DataRow("--csv", "put", ShowFile, "?.csv", "one/*.csv")]
    [DataRow("--csv", "put", "$c = $a * $b", "[ab].csv")]
    [DataRow("--csv", "put", ShowFile, "nomatch*")]
    [DataRow("--csv", "put", ShowFile, "a.csv", "[x")]
    [DataRow("--csv", "put", ShowFile, "a.csv", "a*")]
    [DataRow("--csv", "put", ShowFile, "'?.csv'")]
    public async Task InPlace_RewritesTheFilesMlrRewrites(params string[] arguments) => await AssertBothMatchAsync(Files, ["-I", .. arguments]);

    [TestMethod]
    [DataRow("--icsv --ojson put '$c = 1' a.csv")]
    [DataRow("--icsv --ojson put '$c = $a * $b' a.csv")]
    [DataRow("--icsv --ojson put '$c = \"x  y\" . \"z\"' a.csv")]
    [DataRow("--icsv --ojson put -q 'print FILENAME' '*.csv'")]
    [DataRow("--icsv --ojson cat \"with s*\" \"a\".csv")]
    [DataRow("--icsv --ojson cat one\\c.csv 'a.csv'")]
    [DataRow("--icsv --ojson cat \"one\\\\c.csv\" 'a.csv'")]
    [DataRow("--icsv --ojson put \"$c = \\\"it's\\\"\" a.csv")]
    [DataRow("--icsv --ojson cat it's.csv")]
    [DataRow("--icsv --ojson cat 'a.csv")]
    [DataRow("--icsv --ojson cat a.csv \"")]
    [DataRow("--icsv --ojson put '$c = 1\\n' a.csv")]
    [DataRow("--icsv --ojson cat   'a.csv'   \"b.csv\"  ")]
    [DataRow("--icsv --ojson cat \"'a.csv'\"")]
    [DataRow("-I --icsv --ojson put '$c = 1 * 2' '[ab].csv'")]
    public async Task CommandLineAsCmdPassesIt_MatchesMlr(string commandLine)
    {
        await MatchAsync(Files, OutsideMsys, new RawCommandLineRunner(), commandLine);
        await MatchAsync(Files, InsideMsys, new RawCommandLineRunner(), commandLine);
    }

    /// <summary>
    /// Inside MSYS2 the single quotes are part of two names here. Of two files that are missing mlr names now the one, now the other (the first in 8 of 200
    /// runs), so all but one of the names exist there, and which of them was read or was missing shows how the line was split.
    /// </summary>
    [TestMethod]
    [DataRow("--icsv --ojson cat 'with space.csv'", "'with", "space.csv'")]
    [DataRow("--icsv --ojson cat 'with s*'", "'with")]
    [DataRow("--icsv --ojson cat 'a.csv *", "'a.csv")]
    public async Task CommandLineWithAQuotedSpaceAsCmdPassesIt_MatchesMlr(string commandLine, params string[] namesInsideMsys)
    {
        await MatchAsync(Files, OutsideMsys, new RawCommandLineRunner(), commandLine);

        FixtureTreeBuilder filesInsideMsys = new FixtureTreeBuilder().AddFile("with space.csv", "a,b\n11,12\n").AddFile("a.csv", "a,b\n1,2\n");
        foreach (string name in namesInsideMsys)
        {
            filesInsideMsys.AddFile(name, "a,b\n27,28\n");
        }

        await MatchAsync(filesInsideMsys, InsideMsys, new RawCommandLineRunner(), commandLine);
    }

    [TestMethod]
    [DataRow("--icsv --ojson cat with\\ space.csv 'a.csv'")]
    [DataRow("--icsv --ojson cat it's.csv 'a.csv'")]
    [DataRow("--icsv --ojson cat ' a.csv")]
    [DataRow("--icsv --ojson cat '")]
    public async Task SingleQuotedPartWithoutItsWord_EndsAsMlrsPanic(string commandLine) =>
        await MillerComparer.AssertPanicsAlikeAsync(TestContext, Files, OutsideMsys, new RawCommandLineRunner(), commandLine);

    private static string Text(ProcessResult result) => Encoding.UTF8.GetString(result.StandardOutput.Span);

    private async Task AssertBothMatchAsync(FixtureTreeBuilder files, params string[] arguments)
    {
        await MatchAsync(files, OutsideMsys, arguments);
        await MatchAsync(files, InsideMsys, arguments);
    }

    private Task<ProcessResult> MatchAsync(FixtureTreeBuilder files, Dictionary<string, string?> environment, params string[] arguments) =>
        MatchAsync(files, environment, new ChildProcessRunner(), arguments);

    private async Task<ProcessResult> MatchAsync(FixtureTreeBuilder files, Dictionary<string, string?> environment, IProcessRunner runner, params string[] arguments) =>
        await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, files, environment, runner, arguments);
}
