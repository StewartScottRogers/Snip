namespace Snip.Conformance.Miller;

/// <summary>Compares DKVPX input and output with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerDkvpxDifferentialTests
{
    private const string Csv = "a b,c=d\n\"x,y\",\n\"q\"\"q\",\" lead\"\n\"nl\nx\",a=b\n\"cr\rx\",;:\n\u00e9,\"\t\"\n";
    private const string Quoted = "\"x,y\"=\"a,b\",z=3,\"q\"\"r\"=\"1\"\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(Quoted)]
    [DataRow("\"open=1\n")]
    [DataRow("a=\"x\n\ny\n\",b=1\n")]
    [DataRow("a=\"x\r\ny\",b=1\r\n\r\nc=2\r")]
    [DataRow("")]
    [DataRow("\n\n")]
    [DataRow("\r")]
    [DataRow("a=1,,b=2,\n")]
    [DataRow(",\n=\n=5,\"\"=6\n")]
    [DataRow("\"\"\n")]
    [DataRow("a=1,a=2,2,x\n")]
    [DataRow("a=1,a_2=5,a=3\n")]
    [DataRow("a=\"b\"c,d=e=f,\"g\"h=1\n")]
    [DataRow("\ufeffa=1\n")]
    [DataRow("\ufeff")]
    [DataRow("a=\"")]
    [DataRow("a=\"x\"")]
    [DataRow("a=\"x\"\"")]
    [DataRow("a=007,b=true,c=1.5e3\n")]
    [DataRow("a=1\rb=2\n")]
    public async Task DkvpxInput_ToJson_MatchesMlr(string input) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "-i", "dkvpx", "--ojson", "cat")).ExitCode);

    [TestMethod]
    [DataRow(Quoted)]
    [DataRow("")]
    [DataRow("a=1\r\nb=\"2,3\"\r\n")]
    [DataRow("\"a\nb\"=1\n")]
    [DataRow("a=\"1\u001b[1m\",b=\"x\ty\"\n")]
    public async Task Dkvpx_ReadAndWritten_MatchesMlr(string input) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "--dkvpx", "cat")).ExitCode);

    [TestMethod]
    [DataRow("-o", "dkvpx")]
    [DataRow("-o", "dkvpx", "--ofs", ";", "--ops", ":")]
    [DataRow("-o", "dkvpx", "--ofs", "semicolon", "--ops", ";;")]
    [DataRow("-o", "dkvpx", "--ofs", "", "--ops", "")]
    [DataRow("-o", "dkvpx", "--ors", ";")]
    [DataRow("-o", "dkvpx", "--ors", "crlf")]
    public async Task CsvInput_WrittenAsDkvpx_MatchesMlr(params string[] flags) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, Csv, ["--icsv", .. flags, "cat"])).ExitCode);

    [TestMethod]
    [DataRow("a:1;b:\"2;3\"\n", "--ifs", ";", "--ips", ":")]
    [DataRow("a:1;b:2\n", "--ifs", "semicolon", "--ips", "colon")]
    [DataRow("a=1\u00e9b=2\n", "--ifs", "\u00e9")]
    [DataRow("a=1\"b=2\n", "--ifs", "\"")]
    [DataRow("a=1\nb=2\n", "--ifs", "\\n")]
    [DataRow("a=1 b=2\n", "--ifs", " ", "--repifs")]
    [DataRow("a=1  b=2\n", "--ifs-regex", " +")]
    [DataRow("a:1\n", "--ips-regex", ":+")]
    [DataRow("a=1\r\n", "--irs", "\\r\\n")]
    [DataRow("#c\na=\"\n#x\ny\"\n#\n#", "--skip-comments")]
    [DataRow("#c\na=1\n", "--pass-comments")]
    [DataRow(";c\na=\"\n;x\"\n", "--pass-comments-with", ";")]
    [DataRow("//c\na=1\n", "--skip-comments-with", "//")]
    [DataRow("a=1\n", "-S")]
    [DataRow("a=1\nb=2\n", "--records-per-batch", "1")]
    public async Task DkvpxInput_WithAFlag_MatchesMlr(string input, params string[] flags) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, ["-i", "dkvpx", "--ojson", .. flags, "cat"])).ExitCode);

    [TestMethod]
    [DataRow("--ifs", ";;")]
    [DataRow("--ifs", "")]
    [DataRow("--ips", "::")]
    [DataRow("--irs", ";")]
    public async Task SeparatorTheReaderRefuses_MatchesMlr(string flag, string separator) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, "a=1\n", "-i", "dkvpx", flag, separator, "cat")).ExitCode);

    [TestMethod]
    [DataRow("{\"a\":{\"b\":[1,\"x,y\"]},\"e\":{},\"f\":[]}\n{}\n", "--ijson", "-o", "dkvpx", "cat")]
    [DataRow("a=1\n", "-i", "dkvpx", "-o", "dkvpx", "put", "$b=\"x=y\";$c=IFS.OFS.IPS.OPS.IRS.ORS.FLATSEP")]
    [DataRow("a=1,b=2\n", "-i", "dkvpx", "--onidx", "cat")]
    [DataRow("a=1 b=2\n", "--inidx", "--ifs", " ", "-o", "dkvpx", "cat")]
    [DataRow("a=\"1,2\"\n", "--dkvpx", "-C", "cat")]
    public async Task Dkvpx_WithOtherFormatsAndTheDsl_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);
}
