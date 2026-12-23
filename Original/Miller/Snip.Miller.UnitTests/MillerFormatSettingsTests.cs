using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Gen;
using Snip.Miller.Formats.Json;
using Snip.Miller.Options;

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

    [TestMethod]
    public void Input_GeneratorAndRecutilsOptions_ReachTheReaderSettings()
    {
        MillerOptions options = new();
        options.Reader.GeneratorFieldName = "k";
        options.Reader.GeneratorStart = "2";
        options.Reader.GeneratorStep = "3";
        options.Reader.GeneratorStop = "9";
        options.Reader.RecutilsArrays = true;

        InputFormatSettings settings = MillerFormatSettings.Input(options, new JsonListInput(), null, "(stdin)");

        Assert.AreEqual(new GenReaderOptions { FieldName = "k", Start = "2", Step = "3", Stop = "9" }, settings.Gen);
        Assert.IsTrue(settings.RecutilsArrays);
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void Output_YamlListWrap_IsTheYarrayOption(bool wrap) =>
        Assert.AreEqual(wrap, MillerFormatSettings.Output(new MillerWriterOptions { WrapYamlOutputInOuterList = wrap }, new JsonListInput(), FieldTextStyle.Unchanged).YamlListWrap);

    [TestMethod]
    [DataRow("1", "{\"a\": 1}\n", DisplayName = "full batches")]
    [DataRow("2", "", DisplayName = "the batch in hand is lost")]
    public void Input_RecordsPerBatch_ReachesTheYamlReader(string recordsPerBatch, string expected)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(
            new FakeMillerSystem(), "a: 1\n---\n3\n", "--iyaml", "--ojsonl", "--records-per-batch", recordsPerBatch, "cat");

        Assert.AreEqual((1, expected, "mlr: valid but unmillerable YAML: expected map (object); got int\n"), (exitCode, output, error));
    }
}
