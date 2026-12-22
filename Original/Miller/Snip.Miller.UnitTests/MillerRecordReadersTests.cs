namespace Snip.Miller;

[TestClass]
public sealed class MillerRecordReadersTests
{
    private const string WideThenOne = "{\"name\": \"Jo Ann\", \"n\": 1}\n{\"a   b c\": \"1   x y\", \"d\": 2}\n";

    private const string EndedThenOne = "{\"name\": \"Jo Ann\", \"n\": 1}\n{\"a\": 1, \"b\": \"x\", \"c\": \"y\", \"d\": 2}\n";

    [TestMethod]
    [DataRow("--itsv", "in.tsv", 0, "[\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n", "", DisplayName = "TSV")]
    [DataRow("--itsv", "rag.csv", 0, "[\n{\n  \"a,b\": \"1,2,3\"\n}\n]\n", "", DisplayName = "TSV of CSV text")]
    [DataRow("--icsvlite", "in.csv", 0, "[\n{\n  \"a\": 1,\n  \"b\": 2\n},\n{\n  \"a\": 3,\n  \"b\": 4\n}\n]\n", "", DisplayName = "CSV-lite")]
    [DataRow("--icsvlite", "rag.csv", 1, "", "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv line 2\n", DisplayName = "CSV-lite names the file")]
    public void Read_FormatThatNamesItsInput_GivesMillersOutput(string flag, string file, int expectedExit, string expectedOutput, string expectedError)
    {
        FakeMillerSystem system = new();
        system.Files.Files["in.tsv"] = "a\tb\n1\t2\n";
        system.Files.Files["rag.csv"] = "a,b\n1,2,3\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, flag, "--ojson", "cat", file);

        Assert.AreEqual((expectedExit, expectedOutput, expectedError), (exitCode, output, error));
    }

    /// <summary>Measured with mlr 6.24.0: columns found in the first file split the second, unless an empty line comes between.</summary>
    [TestMethod]
    [DataRow(new[] { "--fw", "--ojsonl", "cat", "one.txt" }, "{\"a\": 1, \"b\": \"x\", \"c\": \"y\", \"d\": 2}\n", DisplayName = "--fw")]
    [DataRow(new[] { "--fixed", "widths:4,5", "--ojsonl", "cat", "one.txt", "two.txt" }, "{\"a\": 1, \"b c\": \"x y\", \"d\": 2}\n{\"ab\": 1, \"cd\": 2}\n", DisplayName = "--fixed over two files")]
    [DataRow(new[] { "--fw", "--ojsonl", "cat", "wide.txt", "one.txt" }, WideThenOne, DisplayName = "--fw keeps the first file's columns")]
    [DataRow(new[] { "--fw", "--ojsonl", "cat", "ended.txt", "one.txt" }, EndedThenOne, DisplayName = "--fw after an empty line")]
    [DataRow(new[] { "--fixed", "", "--ojsonl", "cat", "two.txt" }, "{\"ab\": 1, \"cd\": 2}\n", DisplayName = "an empty --fixed is none")]
    public void Read_FixedWidthPprint_GivesMillersOutput(string[] arguments, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["one.txt"] = "a   b c  d\n1   x y  2\n";
        system.Files.Files["two.txt"] = "ab  cd\n1   2\n";
        system.Files.Files["wide.txt"] = "name    n\nJo Ann  1\n";
        system.Files.Files["ended.txt"] = "name    n\nJo Ann  1\n\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, ["--ipprint", .. arguments]);

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    /// <summary>Measured with mlr 6.24.0: join's left file takes the main <c>--fw</c> as well as join's own.</summary>
    [TestMethod]
    [DataRow(new[] { "--icsv", "--fw", "--ojsonl", "join", "-i", "pprint" }, 0, "{\"full name\": \"Jo Ann\", \"n\": 1, \"m\": 7}\n", "", DisplayName = "main --fw")]
    [DataRow(new[] { "--icsv", "--ojsonl", "join", "-i", "pprint", "--fw" }, 0, "{\"full name\": \"Jo Ann\", \"n\": 1, \"m\": 7}\n", "", DisplayName = "join's --fw")]
    [DataRow(new[] { "--icsv", "--ojsonl", "join", "-i", "pprint", "--fw", "--barred-input" }, 1, "", "mlr: --fixed or --fw not allowed with barred input\n", DisplayName = "barred")]
    public void Read_FixedWidthJoinLeftFile_GivesMillersOutput(string[] flags, int expectedExit, string expectedOutput, string expectedError)
    {
        FakeMillerSystem system = new();
        system.Files.Files["left.txt"] = "full name  n\nJo Ann     1\n";
        system.Files.Files["right.csv"] = "full name,m\nJo Ann,7\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, [.. flags, "-j", "full name", "-f", "left.txt", "right.csv"]);

        Assert.AreEqual((expectedExit, expectedOutput, expectedError), (exitCode, output, error));
    }
}
