using System.IO.Compression;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares what <c>snip data</c> does with bytes that are not UTF-8 with the pinned mlr 6.24.0, which carries bytes (ADR-0420).</summary>
/// <remarks>Input and program files are written here with one character for each byte: <c>\u00ff</c> is the byte <c>FF</c>.</remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRawBytesDifferentialTests
{
    /// <summary>Names and values with a Latin-1 letter, a character cut short, valid characters and a lone byte at the end of a line.</summary>
    private const string Csv = "a\u00e9,b\n\u00ff\u00c3\u00a9,\u00e2\u0082\nx,\u00e9\n";

    /// <summary>One field whose value is <c>a</c>, <c>FF</c>, <c>b</c> and another whose bytes are no UTF-8 but for <c>C3 A9</c>.</summary>
    private const string Dkvp = "x=a\u00ffb,y=\u00e9\u00c3\u00a9\u0080\n";

    /// <summary>What sorts differently by bytes and by UTF-16: lone bytes, two bytes, three bytes and four.</summary>
    private const string ToSort = "a=\u00ff\na=\u00c3\u00a9\na=\u0080\na=Z\na=\u00f0\u009f\u0098\u0080\na=\u00ef\u00bc\u0081\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("a=\u00ff\n", "--idkvp", "--ojson", "cat")]
    [DataRow("a,b\n1,2\n", "--icsv", "--odkvp", "--ofs", @"\xff", "cat")]
    [DataRow("a=1\u00ffb=2\n", "--idkvp", "--ojson", "--ifs", @"\xff", "cat")]
    [DataRow("a\u00e91=1;b=2\n", "--idkvp", "--ojson", "--ifs", ";", "--ips", @"\xe9", "cat")]
    [DataRow("a=1\u00ffb=2\n", "--idkvp", "--ojson", "--ifs", @"\xff\xfe", "cat")]
    [DataRow("a=1\u00ffb=2\u00ff", "--irs", @"\xff", "cat")]
    [DataRow("a=1\n", "--ors", @"\xff", "cat")]
    [DataRow("a\u0080\u0080b\n", "--inidx", "--ifs", @"\x80", "--repifs", "--ojson", "cat")]
    [DataRow("a\u00e9b\n1\u00e92\n", "--icsvlite", "--ojson", "--ifs", @"\xe9", "cat")]
    public async Task ByteInAValueOrSeparator_FromStandardInputAndAFile_MatchesMlr(string input, params string[] arguments)
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder().AddFile("in.txt", Bytes(input));

        ProcessResult fromInput = await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, Bytes(input), arguments);
        ProcessResult fromFile = await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, [], [.. arguments, "in.txt"]);

        Assert.AreEqual((0, 0), (fromInput.ExitCode, fromFile.ExitCode));
        CollectionAssert.AreEqual(fromInput.StandardOutput.ToArray(), fromFile.StandardOutput.ToArray());
    }

    [TestMethod]
    [DataRow("--ocsv")]
    [DataRow("--ocsv", "--quote-all")]
    [DataRow("--ocsvlite")]
    [DataRow("--otsv")]
    [DataRow("--ojson")]
    [DataRow("--ojsonl")]
    [DataRow("--oxtab")]
    [DataRow("--oxtab", "--xvright")]
    [DataRow("--opprint")]
    [DataRow("--opprint", "--right")]
    [DataRow("--opprint", "--barred")]
    [DataRow("--omd")]
    [DataRow("--onidx")]
    [DataRow("--oyaml")]
    public async Task OutputFormat_NamesAndValuesWithBytes_MatchesMlr(params string[] format) =>
        await this.AssertMatchesAsync(Csv, ["--icsv", .. format, "cat"]);

    [TestMethod]
    [DataRow("a\u00e9\tb\n\u00ff\t\u00e2\u0082\n", "--itsv")]
    [DataRow("a\u00e9 \u00ff\nb 3\u00e2\n", "--ixtab")]
    [DataRow("\u00e9  \u00ff\u0080 a\n", "--inidx", "--ifs", "space")]
    [DataRow("a\u00e9 b\n\u00ff  \u00e2\u0082\n", "--ipprint")]
    [DataRow("| a\u00e9 | b |\n| --- | --- |\n| \u00ff | \u00e2\u0082 |\n", "--imd")]
    [DataRow("\u00ef\u00bb\u00bfa,b\n\u00ff,\u00e2\u0082\n", "--icsv")]
    [DataRow("\u00ef\u00bba,b\n1,2\n", "--icsv")]
    [DataRow("a: \u00ff\n", "--iyaml")]
    [DataRow("a: !!binary /w==\n", "--iyaml")]
    [DataRow("a=\u00f0\u009f", "--idkvp", DisplayName = "the file ends inside a character")]
    [DataRow("a=\u00ff\r\nb=\u00e2\r\n", "--idkvp")]
    [DataRow("#\u00e9hi\na=\u00ff\n", "--idkvp", "--pass-comments")]
    [DataRow("\u00e9\u00e9 b\nc    d\n", "--ipprint", "--fixed", "widths:2,3")]
    public async Task InputFormat_Bytes_MatchesMlr(string input, params string[] format) => await this.AssertMatchesAsync(input, [.. format, "--ojson", "cat"]);

    /// <summary>mlr's JSON reader, unlike its others, turns each such byte into U+FFFD, and so half of a surrogate pair that is escaped.</summary>
    [TestMethod]
    [DataRow("{\"a\u00e9\":\"\u00ff\u00e2\u0082\"}\n")]
    [DataRow("{\"a\":\"\\udc80\"}\n")]
    [DataRow("{\"a\":\"\\ud83d\u00ff\"}\n")]
    [DataRow("{\"a\":\"\\ud83d\\ud83d\\ude00\\udc80\"}\n")]
    [DataRow("{\"a\":\"\u00f0\u009f\u0098\u0080\u00ff\"}\n")]
    [DataRow("{\"a\":\u00e9}\n")]
    public async Task JsonInput_Bytes_MatchesMlr(string input) => await this.AssertMatchesAsync(input, "--json", "cat");

    [TestMethod]
    [DataRow("$z=strlen($x);$w=strlen($y)")]
    [DataRow("$z=toupper($x);$w=tolower($y);$v=capitalize($x)")]
    [DataRow("$z=$x[1:2];$w=$y[2:3];$v=truncate($y,1);$u=substr0($y,0,1)")]
    [DataRow("$z=leftpad($x,6,\"*\");$w=format(\"{}:{}\",$x,$y)")]
    [DataRow("$z=sub($x,\".b\",\"c\");$w=gsub($y,\".\",\"c\");$v=gsub($x,\"\",\"-\")")]
    [DataRow("$z=ssub($x,\"\\xff\",\"c\");$w=gssub($y,\"\\xe9\",\"c\");$v=gssub($x,\"\",\"-\")")]
    [DataRow("if($x=~\"a(.)b\"){$z=\"<\\1>\"}")]
    [DataRow("$z=splitax($x,\"\\xff\");$w=$x.$y;$v=$x<$y")]
    [DataRow("$z=md5($x);$w=sha256($y);$v=crc32($x);$u=hex_encode($y);$t=base64_encode($x)")]
    [DataRow("$z=min($x,\"a\\u00e9\");$w=max(\"\\x80\",\"\\u00e9\")")]
    [DataRow("$z=sort([\"\\xff\",\"\\u00e9\",\"\\x80\",\"z\",\"\\U0001f600\",\"\\uff01\"]);$w=sort([\"\\xff\",\"\\u00e9\",\"\\x80\",\"Z\"],\"c\")")]
    [DataRow("$z=utf8_to_latin1(\"caf\\u00e9\");$w=utf8_to_latin1($y);$v=latin1_to_utf8($x)")]
    [DataRow("$z=latin1_to_utf8([$x,{\"\u00c3\u00a9\":$y}]);$w=utf8_to_latin1([$x,$y,\"caf\u00e9\",[\"\u65e5\"]]);$v=latin1_to_utf8($*)")]
    [DataRow("$z=clean_whitespace([$x,{\"k  k\":$y}]);$w=clean_whitespace(\" \".$x.\"  \".$y);$v=substr0([$x],0,3)")]
    [DataRow("print $x;emit {\"k\":$y};eprint $y;dump {\"d\":$x}")]
    [DataRow("$z=\"q\" =~ $x")]
    public async Task DslOnBytes_MatchesMlr(string program) => await this.AssertMatchesAsync(Dkvp, "--ojson", "put", program);

    [TestMethod]
    [DataRow(ToSort, "sort", "-f", "a")]
    [DataRow(ToSort, "sort", "-c", "a")]
    [DataRow(ToSort, "sort", "-t", "a")]
    [DataRow(ToSort, "stats1", "-a", "min,max,mode,minlen,maxlen,distinct_count", "-f", "a")]
    [DataRow(ToSort, "count-distinct", "-f", "a")]
    [DataRow("\u00ff=1,\u00c3\u00a9=2,\u0080=3,z=4\n", "sort-within-records")]
    [DataRow("a=\u00c3\u00a9,b=\u00e2\u0082\u00ac\n", "utf8-to-latin1")]
    [DataRow("a=\u00e9\u00c3\u00a9\n", "latin1-to-utf8")]
    [DataRow("\u00c3\u00a9,v\n\u00c3\u00a9,1\n", "--csv", "utf8-to-latin1", DisplayName = "a CSV heading stays as it was, utf8-to-latin1")]
    [DataRow("\u00e9,v\n\u00e9,1\n", "--csv", "latin1-to-utf8", DisplayName = "a CSV heading stays as it was, latin1-to-utf8")]
    [DataRow("n\u00e9=\u00e9\n", "latin1-to-utf8", DisplayName = "a field name stays as it was, latin1-to-utf8")]
    [DataRow("a=x\u00ffy z\n", "case", "-u", "-v", "-f", "a")]
    [DataRow("a=x\u00ffy z\n", "case", "-s", "-v", "-f", "a")]
    [DataRow("a=x\u00ffy z\n", "case", "-t", "-v", "-f", "a")]
    [DataRow("a=X\u00ffY z\n", "case", "-l", "-v", "-f", "a")]
    [DataRow("a=x\u00ffy z\n", "format-values", "-s", "%q")]
    [DataRow("a=x\u00ffy\n", "nest", "--explode", "--values", "--across-records", "-f", "a", "--nested-fs", @"\xff")]
    public async Task VerbOnBytes_MatchesMlr(string input, params string[] arguments) => await this.AssertMatchesAsync(input, arguments);

    /// <summary>mlr reads such a byte in a program as U+FFFD, and shows one for each in an error.</summary>
    [TestMethod]
    [DataRow("$b = \"\u00ff\" . \"\\xff\";$c = \"a\u00ff\" == \"a\\xff\"; # \u00e9\n", 0)]
    [DataRow("${\u00e9} = 1", 0)]
    [DataRow("$b = \u00e2\u0082", 0, DisplayName = "a local variable of that name")]
    [DataRow("$b = \"x\" \u00f0\u009f\u0098 1", 1)]
    [DataRow("$b = \"\u00ff\" \"\u00e2\u0082\"", 1)]
    public async Task ProgramFileWithBytes_MatchesMlr(string program, int exitCode)
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder().AddFile("p.mlr", Bytes(program));

        ProcessResult result = await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, Bytes("a=1\n"), "put", "-f", "p.mlr");

        Assert.AreEqual(exitCode, result.ExitCode);
    }

    [TestMethod]
    public async Task OtherFilesWithBytes_MatchMlr()
    {
        FixtureTreeBuilder files = new FixtureTreeBuilder()
            .AddFile("t.csv", Bytes("b\u00e9,a\n"))
            .AddFile("left.dkvp", Bytes("k=\u00ff,w=1\nk=\u00e9,w=2\n"));

        await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, Bytes("a=1\n"), "template", "-t", "t.csv");
        await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, Bytes("k=\u00e9,v=3\n"), "join", "--ul", "-j", "k", "-f", "left.dkvp");
    }

    /// <summary>A file with such bytes in names, values and comments, longer than the readers' buffers, comes back byte for byte.</summary>
    [TestMethod]
    [DataRow("--csv", "x.csv", false)]
    [DataRow("--csvlite", "x.csv", false)]
    [DataRow("--tsv", "x.tsv", false)]
    [DataRow("--dkvp", "x.dkvp", false)]
    [DataRow("--csv", "x.csv.gz", true)]
    public async Task InPlace_FileWithBytes_ComesBackByteForByte(string format, string name, bool isCompressed)
    {
        byte[] content = Bytes(LongFile(format));
        FixtureTreeBuilder files = new FixtureTreeBuilder().AddFile(name, isCompressed ? Gzip(content) : content);
        string[] arguments = [format, "--pass-comments", "cat", name];

        ProcessResult read = await MillerComparer.AssertMatchesOnFilesAsync(TestContext, files, [], arguments);

        CollectionAssert.AreEqual(content, read.StandardOutput.ToArray());
        if (!isCompressed)
        {
            await MillerComparer.AssertMatchesWithWrittenFilesAsync(TestContext, files, new ChildProcessRunner(), ["-I", .. arguments]);
        }
    }

    private async Task AssertMatchesAsync(string input, params string[] arguments) =>
        await MillerComparer.AssertMatchesOnFilesAsync(TestContext, new FixtureTreeBuilder(), Bytes(input), arguments);

    private static string LongFile(string format)
    {
        string separator = format == "--tsv" ? "\t" : ",";
        IEnumerable<string> lines = Enumerable.Range(0, 6000).Select(number => format == "--dkvp"
            ? $"\u00e9={number},b=\u00f0\u009f\u0098\u0080\u00e2\u0082\n"
            : $"{number}{separator}\u00f0\u009f\u0098\u0080\u00e2\u0082\n");
        return "#\u00e9\n" + (format == "--dkvp" ? string.Empty : $"\u00e9{separator}b\n") + string.Concat(lines);
    }

    private static byte[] Gzip(byte[] content)
    {
        using MemoryStream packed = new();
        using (GZipStream gzip = new(packed, CompressionLevel.Fastest))
        {
            gzip.Write(content);
        }

        return packed.ToArray();
    }

    private static byte[] Bytes(string oneCharacterForEachByte) => Encoding.Latin1.GetBytes(oneCharacterForEachByte);
}
