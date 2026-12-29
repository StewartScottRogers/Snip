using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>
/// Compares <c>altkv</c>, <c>case</c>, <c>regularize</c>, <c>remove-empty-columns</c>, <c>sort-within-records</c>,
/// <c>sparsify</c>, <c>template</c> and <c>unspace</c> with the pinned mlr 6.24.0.
/// </summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerFieldsVerbsDifferentialTests
{
    private const string NestedJson =
        "{\"b\":{\"y\":1,\"x\":{\"q\":[{\"d\":1,\"c\":2}],\"p\":2}},\"a\":\"\",\"c\":true,\"d\":{},\"e\":\"{}\",\"f\":null,\"g\":[]}\n";

    private const string NumberedNames = "1=a,2=,3=c,10=d,01=e,x2=f,x10=g,x02=h\n";

    private const string LettersOfManyKinds =
        "aB éÀ=straße ΟΔΟΣ don't,ǆ ﬁn=ǆ ﬁn ŉ ᾳ,İI ıi=İI ıi,ΑΣ.Α=ΑΣ..Α 1ST 0XFF,𐐀𐐨=ა Ა 漢a,n=0xff\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("altkv")]
    [DataRow("case")]
    [DataRow("regularize")]
    [DataRow("remove-empty-columns")]
    [DataRow("sort-within-records")]
    [DataRow("sparsify")]
    [DataRow("template")]
    [DataRow("unspace")]
    public async Task Run_HelpAndUnknownOption_MatchMlr(string verb)
    {
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "--help")).ExitCode);
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "help", "verb", verb)).ExitCode);
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, verb, "-q", "in.csv")).ExitCode);
    }

    [TestMethod]
    [DataRow("case", "-f")]
    [DataRow("sort-within-records", "-f")]
    [DataRow("sparsify", "-s")]
    [DataRow("sparsify", "-f")]
    [DataRow("template", "-f")]
    [DataRow("template", "-t")]
    [DataRow("template", "--fill-with")]
    [DataRow("unspace", "-f")]
    [DataRow("template", "in.csv")]
    [DataRow("case", "-f", "a", "in.csv")]
    [DataRow("case", "then", "nosuch", "in.csv")]
    [DataRow("sort-within-records", "-r", "(", "in.csv")]
    [DataRow("sort-within-records", "-r", "(?=a)", "in.csv")]
    [DataRow("sort-within-records", "-f", "a,b", "-r", "then", "cat", "in.csv")]
    public async Task Run_MissingOrBadValue_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    [DataRow("altkv")]
    [DataRow("--ojson", "altkv", "then", "put", "$n=NR")]
    [DataRow("sort-within-records")]
    [DataRow("sort-within-records", "-n")]
    [DataRow("sort-within-records", "-r")]
    [DataRow("sort-within-records", "-r", "+", "altkv")]
    [DataRow("sort-within-records", "-r", "^x")]
    [DataRow("sort-within-records", "-r", "\"^X\"i", "-n")]
    [DataRow("sort-within-records", "-f", "x2,x10,1")]
    [DataRow("sort-within-records", "-f", "x2,x10,1", "-n")]
    [DataRow("sort-within-records", "-r", "-f", "x2")]
    [DataRow("sort-within-records", "-f", "")]
    [DataRow("sparsify")]
    [DataRow("sparsify", "-s", "c")]
    [DataRow("sparsify", "-f", "1,3")]
    [DataRow("sparsify", "-f", "")]
    [DataRow("template", "-f", "x2,z,1")]
    [DataRow("--ojson", "template", "-f", "x2,z,x2", "--fill-with", "3", "then", "put", "$t=typeof($z)")]
    [DataRow("--ojson", "template", "-f", "")]
    [DataRow("template", "-f", "1,2", "--", "then", "cat")]
    public async Task Run_NumberedNames_MatchesMlr(params string[] arguments) =>
        await AssertInputMatchesAsync(NumberedNames, arguments);

    [TestMethod]
    [DataRow("altkv")]
    [DataRow("remove-empty-columns")]
    [DataRow("sort-within-records")]
    [DataRow("sort-within-records", "-r")]
    [DataRow("sort-within-records", "-r", "-n")]
    [DataRow("sort-within-records", "-r", "^[a-c]")]
    [DataRow("sparsify")]
    [DataRow("sparsify", "-s", "{}")]
    [DataRow("sparsify", "-s", "[]")]
    [DataRow("template", "-f", "z,b")]
    [DataRow("case", "-u")]
    [DataRow("unspace", "-f", "X")]
    public async Task Run_NestedJson_MatchesMlr(params string[] arguments)
    {
        await AssertInputMatchesAsync(NestedJson, ["--json", .. arguments]);
        await AssertInputMatchesAsync(NestedJson, ["--ijson", "--ocsv", .. arguments]);
    }

    /// <summary>mlr writes a row with more values, or fewer, than the CSV heading above it has names, and exits 0; so does <c>snip data</c>.</summary>
    [TestMethod]
    [DataRow("id,name,fax,note\n1,ada,,\n2,bob,,late\n", "skip-trivial-records", "then", "sparsify")]
    [DataRow("id,name,fax,note\n2,bob,,late\n1,ada,,\n", "skip-trivial-records", "then", "sparsify")]
    [DataRow("id,name,fax,note\n1,ada,,\n2,bob,,late\n", "sparsify")]
    public async Task Sparsify_CsvRowsOfOtherLengthsThanTheHeading_MatchesMlr(string input, params string[] verbs) =>
        await AssertInputMatchesAsync(input, ["--csv", .. verbs]);

    [TestMethod]
    [DataRow("-u")]
    [DataRow("-l")]
    [DataRow("-s")]
    [DataRow("-t")]
    public async Task Case_NonAsciiLetters_MatchesMlr(string style)
    {
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", style);
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", "-k", style);
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", "-v", style);
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", "-f", "aB éÀ,n", style);
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", "-k", "-f", "ΑΣ.Α", style);
        await AssertInputMatchesAsync(LettersOfManyKinds, "case", "-v", "-f", "ΑΣ.Α", style);
    }

    [TestMethod]
    [DataRow("unspace")]
    [DataRow("unspace", "-k")]
    [DataRow("unspace", "-v")]
    [DataRow("unspace", "-f", ".", "-k", "-v")]
    [DataRow("--ojson", "unspace", "-f", "", "then", "put", "$t=typeof($ef)")]
    public async Task Unspace_NamesAndValues_MatchesMlr(params string[] arguments) =>
        await AssertInputMatchesAsync("a b=c d,e  f=1 2,g h=3,a_b=9\n", arguments);

    [TestMethod]
    [DataRow("regularize")]
    [DataRow("remove-empty-columns", "then", "put", "$n=NR")]
    public async Task Run_SeveralRecords_MatchesMlr(params string[] arguments) =>
        await AssertInputMatchesAsync("c=1,a=,b=\na=5,d=4\nb=,a=,c=7\nd=7,a=8\n", arguments);

    [TestMethod]
    [DataRow("--icsv", "--ojson", "template", "-t", "colors.csv", "shapes.csv")]
    [DataRow("--icsv", "--ocsv", "template", "-t", "colors.csv", "--fill-with", "N/A", "shapes.csv")]
    [DataRow("--icsv", "--ocsv", "template", "-t", "colors.csv", "-f", "k,color", "shapes.csv")]
    public async Task Template_File_MatchesMlr(params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, arguments)).ExitCode);

    [TestMethod]
    public async Task Template_FileWithBareQuote_MatchesMlr()
    {
        ProcessResult mlr = await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "template", "-t", "sparse.jsonl", "in.csv");

        Assert.AreEqual(1, mlr.ExitCode);
        Assert.Contains("bare \" in non-quoted-field", Encoding.UTF8.GetString(mlr.StandardError.Span));
    }

    [TestMethod]
    [OSCondition(OperatingSystems.Windows)]
    public async Task Template_MissingFile_GivesWindowsErrorText_MatchesMlr() =>
        await AssertMissingTemplateMatchesAsync("The system cannot find the file specified.");

    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task Template_MissingFile_GivesUnixErrorText_MatchesMlr() =>
        await AssertMissingTemplateMatchesAsync("no such file or directory");

    [TestMethod]
    [DataRow("bom.csv", 0)]
    [DataRow("bom-and-quote.csv", 1)]
    [DataRow("bom-only.csv", 0)]
    [DataRow("two-boms.csv", 0)]
    [DataRow("nul.csv", 0)]
    [DataRow("crlf.csv", 0)]
    [DataRow("cr-at-end.csv", 0)]
    [DataRow("no-end.csv", 0)]
    [DataRow("empty.csv", 1)]
    [DataRow("blank-first.csv", 0)]
    [DataRow("repeated.csv", 0)]
    [DataRow("latin1-below.csv", 0)]
    [DataRow("folder", 1)]
    [DataRow("folder/", 1)]
    [DataRow(".", 1)]
    [DataRow("in.csv/x", 1)]
    [DataRow("folder/nosuch", 1)]
    [DataRow("nosuch/x", 1)]
    [DataRow("", 1)]
    public async Task Template_UnusualFile_MatchesMlr(string file, int exitCode) =>
        Assert.AreEqual(exitCode, (await AssertUnusualFilesMatchAsync("--icsv", "--ojson", "template", "-t", file, "in.csv")).ExitCode);

    /// <summary>mlr reads the file while it first parses the command line, so what is wrong with the file comes before what is wrong after it.</summary>
    [TestMethod]
    [DataRow("template", "-t", "nosuch.csv", "then", "nosuchverb", "in.csv")]
    [DataRow("template", "-t", "nosuch.csv", "-q", "in.csv")]
    [DataRow("template", "-t", "folder", "-t", "in.csv", "in.csv")]
    [DataRow("template", "-t", "in.csv", "then", "nosuchverb", "in.csv")]
    [DataRow("template", "-q", "-t", "nosuch.csv", "in.csv")]
    [DataRow("nosuchverb", "then", "template", "-t", "nosuch.csv", "in.csv")]
    [DataRow("--tz", "Nosuch/Zone", "template", "-t", "nosuch.csv", "in.csv")]
    [DataRow("template", "-t", "nosuch.csv", "nosuch-input.csv")]
    [DataRow("put", "$x=", "then", "template", "-t", "nosuch.csv", "in.csv")]
    public async Task Template_FileAndAnotherError_ReportsTheOneMlrDoes(params string[] arguments) =>
        Assert.AreEqual(1, (await AssertUnusualFilesMatchAsync(["--icsv", "--ojson", .. arguments])).ExitCode);
    /// <summary>Everything else that reads a whole file through <c>MillerDiskFiles</c>, which keeps a byte order mark as mlr does.</summary>
    [TestMethod]
    [DataRow("-s", "bom.args", "in.csv")]
    [DataRow("-s", "folder", "in.csv")]
    [DataRow("--icsv", "--ojson", "--files", "folder", "cat")]
    [DataRow("--icsv", "--ojson", "--files", "bom.files", "cat")]
    [DataRow("--icsv", "--ojson", "put", "-f", "bom.mlr", "in.csv")]
    [DataRow("--icsv", "--ojson", "filter", "-f", "bom.mlr", "in.csv")]
    [DataRow("--icsv", "--ojson", "put", "-f", "programs", "in.csv")]
    public async Task Run_OtherWholeFiles_MatchMlr(params string[] arguments) =>
        Assert.AreEqual(1, (await AssertUnusualFilesMatchAsync(arguments)).ExitCode);

    [TestMethod]
    [DataRow("bom.rc")]
    [DataRow("folder")]
    public async Task Mlrrc_ByteOrderMarkOrFolder_MatchesMlr(string file)
    {
        (ProcessResult mlr, _) = await MillerComparer.AssertMatchesOnFilesCountingStartedCommandsAsync(
            TestContext, UnusualFiles, new Dictionary<string, string?> { ["MLRRC"] = file }, string.Empty, "--icsv", "cat", "in.csv");

        Assert.AreEqual(1, mlr.ExitCode);
    }

    private static readonly FixtureTreeBuilder UnusualFiles = new FixtureTreeBuilder()
        .AddFile("in.csv", "a,b\n1,2\n")
        .AddFile("bom.csv", "\uFEFFa,b\n")
        .AddFile("bom-and-quote.csv", "\uFEFF\"a\",b\n")
        .AddFile("bom-only.csv", "\uFEFF")
        .AddFile("two-boms.csv", "\uFEFF\uFEFFa,b\n")
        .AddFile("nul.csv", "a\0,b\n")
        .AddFile("crlf.csv", "a,b\r\n1,2\r\n")
        .AddFile("cr-at-end.csv", "a,b\r")
        .AddFile("no-end.csv", "a,b")
        .AddFile("empty.csv", string.Empty)
        .AddFile("blank-first.csv", "\na,b\n")
        .AddFile("repeated.csv", "a,a,b\n")
        .AddFile("latin1-below.csv", [.. "a,b\n"u8, 0xE9])
        .AddDirectory("folder")
        .AddFile("bom.args", "\uFEFF--icsv --ojson cat\n")
        .AddFile("bom.files", "\uFEFFin.csv\n")
        .AddFile("bom.rc", "\uFEFFojson\n")
        .AddFile("bom.mlr", "\uFEFF$c=1\n")
        .AddFile("programs/a.mlr", "\uFEFF$c=1\n");

    private Task<ProcessResult> AssertUnusualFilesMatchAsync(params string[] arguments) =>
        MillerComparer.AssertMatchesOnFilesAsync(TestContext, UnusualFiles, [], arguments);

    private async Task AssertMissingTemplateMatchesAsync(string reason)
    {
        ProcessResult mlr = await MillerComparer.AssertMatchesAsync(TestContext, "--icsv", "template", "-t", "nosuch.csv", "in.csv");

        Assert.AreEqual(1, mlr.ExitCode);
        Assert.AreEqual($"mlr template: cannot read template file: open nosuch.csv: {reason}\n", Encoding.UTF8.GetString(mlr.StandardError.Span));
    }

    private async Task AssertInputMatchesAsync(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);
}
