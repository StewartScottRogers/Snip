namespace Snip.Miller;

[TestClass]
public sealed class MillerFormatSettingsTests
{
    [TestMethod]
    [DataRow("--pass-comments", 0, "# hello\n[\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n", "", DisplayName = "pass")]
    [DataRow("--skip-comments", 0, "[\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n", "", DisplayName = "skip")]
    [DataRow("--ojson", 1, "", "mlr: CSV header/data length mismatch 1 != 2 at filename com.csv row 2\n", DisplayName = "as data")]
    public void Input_CommentHandling_GivesMillersOutput(string flag, int expectedExit, string expectedOutput, string expectedError)
    {
        FakeMillerSystem system = new();
        system.Files.Files["com.csv"] = "# hello\na,b\n1,2\n";

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "--icsv", "--ojson", flag, "cat", "com.csv");

        Assert.AreEqual((expectedExit, expectedOutput, expectedError), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("--icsv", "{\"a\": 1, \"b\": \"x,y\"}\n", DisplayName = "csv trims")]
    [DataRow("--icsvlite", "{\"a\": 1, \"b\": \"  \\\"x\", \"3\": \"y\\\"\"}\n", DisplayName = "csvlite keeps the space")]
    public void Input_CsvTrimLeadingSpace_ReachesOnlyTheCsvReader(string format, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            new FakeMillerSystem(), "a,b\n1,  \"x,y\"\n", format, "--ojsonl", "--ragged", "--csv-trim-leading-space", "cat");

        Assert.AreEqual((0, expected, string.Empty), (exitCode, output, error));
    }

    [TestMethod]
    public void Input_FieldSeparatorName_IsResolved()
    {
        (int exitCode, string output, _) = FakeMillerSystem.RunWith(new FakeMillerSystem(), "a;b\n1;2\n", "--icsv", "--ifs", "semicolon", "--ojson", "cat");

        Assert.AreEqual((0, "[\n{\n  \"a\": 1,\n  \"b\": 2\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    [DataRow(new[] { "--ifs-regex", " +" }, "x=1  y=2\n", DisplayName = "field separator regex")]
    [DataRow(new[] { "--ips-regex", ":", "--ifs", "|" }, "x:1|y:2\n", DisplayName = "pair separator regex")]
    [DataRow(new[] { "--ifs", "space", "--repifs" }, "x=1  y=2\n", DisplayName = "repeated separator")]
    public void Input_SeparatorOptions_SplitAsMillerDoes(string[] flags, string input)
    {
        (int exitCode, string output, _) = FakeMillerSystem.RunWith(new FakeMillerSystem(), input, [.. flags, "--ojson", "cat"]);

        Assert.AreEqual((0, "[\n{\n  \"x\": 1,\n  \"y\": 2\n}\n]\n"), (exitCode, output));
    }

    [TestMethod]
    public void Output_BadSeparator_GivesMillersMessage()
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run("--ocsv", "--ofs", "ab", "-n", "cat");

        Assert.AreEqual((1, string.Empty, "mlr: for CSV, OFS can only be a single character\n"), (exitCode, output, error));
    }
}
