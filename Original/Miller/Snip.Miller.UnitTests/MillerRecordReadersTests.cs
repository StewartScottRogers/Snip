namespace Snip.Miller;

[TestClass]
public sealed class MillerRecordReadersTests
{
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
}
