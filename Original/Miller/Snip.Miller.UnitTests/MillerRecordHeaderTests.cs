namespace Snip.Miller;

/// <summary>The header <c>unsparsify --from-header</c> and <c>--only-header</c> see. Each expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerRecordHeaderTests
{
    [TestMethod]
    [DataRow("a=1,b=\na=3,b=\na=7,c=,d=\n", "cut", "-f", "a", "then", "unsparsify", "--from-header", "in.csv", "two.csv")]
    [DataRow("a=1,b=\na=3,b=\nc=,d=,a=7\n", "cut", "-f", "a", "then", "unsparsify", "--only-header", "in.csv", "two.csv")]
    [DataRow("a=7,c=,d=\na=3,b=\na=1,b=\n", "tac", "then", "cut", "-f", "a", "then", "unsparsify", "--from-header", "in.csv", "two.csv")]
    [DataRow("count=3,c=,d=,a=\n", "count", "then", "unsparsify", "--from-header", "in.csv", "two.csv", "empty.csv")]
    [DataRow("count=2,e=,f=\n", "count", "then", "unsparsify", "--from-header", "in.csv", "names.csv")]
    [DataRow("i=1\n", "seqgen", "--start", "1", "--stop", "1", "then", "unsparsify", "--from-header", "in.csv")]
    [DataRow("a=1,b=\na=3,b=\n", "join", "--np", "--ul", "-j", "a", "-f", "in.csv", "then", "cut", "-f", "a", "then", "unsparsify", "--from-header", "two.csv")]
    [DataRow("a=1,b=\na=3,b=\n", "join", "-s", "--np", "--ul", "-j", "a", "-f", "in.csv", "then", "cut", "-f", "a", "then", "unsparsify", "--from-header", "two.csv")]
    [DataRow("a=9\n", "join", "--np", "--ul", "-i", "dkvp", "-j", "a", "-f", "left.dkvp", "then", "cut", "-f", "a", "then", "unsparsify", "--from-header", "two.csv")]
    public void Run_CsvInput_GivesEachRecordItsOwnHeader(string expected, params string[] arguments) => AssertRuns(expected, ["--icsv", .. arguments]);

    [TestMethod]
    public void Run_InputWithoutHeaders_FillsNothing() =>
        AssertRuns("a=9\n", "cut", "-f", "a", "then", "unsparsify", "--from-header", "left.dkvp");

    private static void AssertRuns(string expected, params string[] arguments)
    {
        FakeMillerSystem system = new();
        system.Files.Files["two.csv"] = "c,d,a\n5,6,7\n";
        system.Files.Files["empty.csv"] = string.Empty;
        system.Files.Files["names.csv"] = "e,f\n";
        system.Files.Files["left.dkvp"] = "a=9,x=1\n";

        Assert.AreEqual((0, expected, string.Empty), FakeMillerSystem.RunWith(system, string.Empty, arguments));
    }
}
