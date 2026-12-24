namespace Snip.Miller.VerbWiring;

[TestClass]
public sealed class MillerJoinLeftRecordsTests
{
    [TestMethod]
    [DataRow(new[] { "--icsv", "--ojson", "join", "-i", "csv", "-j", "a", "-f", "rag.csv", "in.csv" }, "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv row 2\n", DisplayName = "malformed left file")]
    [DataRow(new[] { "--icsv", "--ojson", "join", "-i", "json", "-j", "a", "-f", "in.csv", "in.csv" }, "mlr: invalid character 'a' looking for beginning of value\n", DisplayName = "left file in another format")]
    public void ReadLeftRecords_BadLeftFile_StopsWithMillersMessage(string[] arguments, string expected)
    {
        FakeMillerSystem system = new();
        system.Files.Files["rag.csv"] = "a,b\n1,2,3\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, arguments);

        Assert.AreEqual((1, string.Empty, expected), (exitCode, output, error));
    }

    [TestMethod]
    public void ReadLeftRecords_UnpairedOnBothSides_GivesMillersOutput()
    {
        FakeMillerSystem system = new();
        system.Files.Files["left.dkvp"] = "a=1,x=left1\na=3,x=left3\n";

        (int exitCode, string output, _) = FakeMillerSystem.RunWith(system, string.Empty, "--c2p", "join", "--ul", "--ur", "-j", "a", "-f", "left.dkvp", "in.csv");

        Assert.AreEqual((0, "a b\n1 2\n3 4\n\na=1 x=left1\na=3 x=left3\n"), (exitCode, output));
    }

    [TestMethod]
    public void ReadLeftRecords_NullLeftFile_Throws()
    {
        MillerJoinLeftRecords records = new(new Options.MillerOptions(), new MillerInputOpener(new FakeMillerFiles(), TextWriter.Null, new MillerPrepipe(new FakeMillerSystem(), TextReader.Null)), new FakeMillerFiles().ReadText);

        Assert.ThrowsExactly<ArgumentNullException>(() => records.ReadLeftRecords(null!));
    }
}
