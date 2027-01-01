using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares recutils input and output with the pinned mlr 6.24.0.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class MillerRecutilsDifferentialTests
{
    private const string Books =
        "%rec: Book\n\n\nTitle: A\nAuthor: x\nAuthor: y\nNotes: x\n+ y\n+z\n+  w\n+\nEmpty:\n+ filled\nLong: hello \\\nworld\nN: 007\nH: 0x10\n\nTitle:  B\nLast: 2\\\n";

    private const string Nested =
        "{\"a b\":\"x\\ny\",\"c\":{\"d\":1,\"e\":[1,2]},\"f\":\"\",\"g\":[],\"h\":{},\"i\":\"r\\r\\n\",\"j\":null}\n{}\n{\"k\":1}\n";

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(Books, "--irecutils", "--ojson", "cat")]
    [DataRow(Books, "--recutils", "cat")]
    [DataRow(Books, "--recutils-arrays", "--irecutils", "--ojson", "cat")]
    [DataRow(Books, "--recutils", "--recutils-arrays", "cat")]
    [DataRow(Books, "--irecutils", "--ocsv", "unsparsify")]
    [DataRow(Books, "--irecutils", "--ojson", "--no-dedupe-field-names", "cat")]
    [DataRow(Books, "-S", "--irecutils", "--ojson", "cat")]
    [DataRow(Books, "--irecutils", "--ojson", "--irs", ";", "--ifs", ";", "--ips", "=", "cat")]
    [DataRow("a,b.c\n1,\"x\ny\"\n,\n", "--icsv", "--orecutils", "cat")]
    [DataRow("a,b\n1,2\n", "--icsv", "--orecutils", "--ofs", ";", "--ors", "X", "--ops", "=", "cat")]
    [DataRow("a,b\n1,2\n", "--icsv", "--orecutils", "head", "-n", "0")]
    [DataRow(Nested, "--ijson", "--orecutils", "cat")]
    [DataRow(Nested, "--ijson", "--orecutils", "--no-auto-flatten", "cat")]
    [DataRow(Nested, "--ijson", "--orecutils", "-C", "cat")]
    [DataRow("a: 1\r\nb: 2\r\n+ 3\r\n\r\nc: 4\\\r\n5\r\n", "--irecutils", "--ojson", "cat")]
    [DataRow("a: 1\nb: 2", "--recutils", "cat")]
    [DataRow("a: 1\r", "--irecutils", "--ojson", "cat")]
    [DataRow("", "--irecutils", "--ojson", "cat")]
    [DataRow("\n\n\n", "--recutils", "cat")]
    [DataRow("\ufeffa: 1\n: v\n", "--irecutils", "--ojson", "cat")]
    [DataRow("a: 1\n#x\nb: 2\n\n#y\n\nc: 3\n\n#z\n", "--irecutils", "--ojson", "--skip-comments", "cat")]
    [DataRow("a: 1\n#x\nb: 2\n\n#y\n\nc: 3\n\n#z\n", "--irecutils", "--ojson", "--pass-comments", "cat")]
    [DataRow("a: 1\n;x\n", "--irecutils", "--ojson", "--pass-comments-with", ";", "cat")]
    [DataRow("a: 1\n", "-i", "recutils", "-o", "recutils", "put", "-q", "tee > stdout, $*")]
    public async Task Cat_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    [TestMethod]
    [DataRow("a: 1\n\n# c\nb: 2\n", "--irecutils", "--ojson", "cat")]
    [DataRow("a: 1\n\nbad\n\nc: 3\n", "--irecutils", "--ojson", "--records-per-batch", "1", "cat")]
    [DataRow("Foo:bar\n", "--irecutils", "cat")]
    [DataRow("+ x\n", "--irecutils", "cat")]
    [DataRow("a: 1\n \n", "--irecutils", "cat")]
    [DataRow("\\\n", "--irecutils", "cat")]
    [DataRow("a\t\"b\" \u00e9\n", "--irecutils", "cat")]
    public async Task BrokenInput_MatchesMlr(string input, params string[] arguments) =>
        Assert.AreEqual(1, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, arguments)).ExitCode);

    /// <summary>
    /// mlr may end before it has taken the second of two bad lines, and then reports the first: the same records, the same exit code, the other line in
    /// the message. A run of mlr that answers exactly so is repeated (ADR-0586).
    /// </summary>
    [TestMethod]
    public async Task BrokenInput_TwoBadLines_ReportsTheLaterAsMlrNearlyAlwaysDoes()
    {
        const string Records = "[\n{\n  \"a\": 1\n},\n{\n  \"c\": 3\n},\n{\n  \"d\": 4\n}\n]\n";

        ProcessResult result = await MillerComparer.AssertMatchesRepeatingOtherMlrAnswersAsync(
            TestContext,
            new FixtureTreeBuilder(),
            "a: 1\n\nbad\n\nc: 3\n\nworse\n\nd: 4\n",
            mlr => MillerComparer.IsFailure(mlr, Records, "mlr: recutils: missing \":\" field separator in line \"bad\"\n"),
            "--irecutils", "--ojson", "--records-per-batch", "2", "cat");

        Assert.AreEqual(1, result.ExitCode);
        Assert.AreEqual(Records, Encoding.UTF8.GetString(result.StandardOutput.Span));
        Assert.AreEqual("mlr: recutils: missing \":\" field separator in line \"worse\"\n", Encoding.UTF8.GetString(result.StandardError.Span));
    }
}
