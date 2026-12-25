namespace Snip.Miller;

/// <summary>An absent value in a record that is written, or whose text a verb needs. Each expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class MillerAbsentFieldTests
{
    private const string Input = "a=1\na=2\na=3\n";
    private const string AbsentAtSecond = "NR==2{$c=[$a,$nosuch]}";
    private const string CodingError = "mlr: internal coding error: absent-values should not have been assigned\n";
    private const string DataError = CodingError + "mlr: exiting due to data error\n";
    private const string FirstRecord = "[\n{\n  \"a\": 1\n}";

    [TestMethod]
    [DataRow(0, "a=1\na=2,c.1=2,c.2=(absent)\na=3\n", "", "put", AbsentAtSecond)]
    [DataRow(1, FirstRecord, DataError, "--ojson", "put", AbsentAtSecond)]
    [DataRow(1, "{\"a\": 1}\n", DataError, "--ojsonl", "put", AbsentAtSecond)]
    [DataRow(1, "", CodingError, "--oxtab", "--no-auto-flatten", "put", AbsentAtSecond)]
    [DataRow(1, "", CodingError, "--ojson", "put", AbsentAtSecond, "then", "count-distinct", "-f", "c")]
    [DataRow(1, "", CodingError, "--ojson", "put", AbsentAtSecond, "then", "json-parse")]
    [DataRow(1, "", CodingError, "--ojson", "put", "$c=string([$nosuch])")]
    [DataRow(1, "1\n" + FirstRecord + "2\n", DataError, "--ojson", "put", AbsentAtSecond + "print NR")]
    [DataRow(1, FirstRecord, "1\n2\n3\nend\n" + DataError, "--ojson", "put", AbsentAtSecond + "eprint NR; end{eprint \"end\"}")]
    public void Run_AbsentInARecord_EndsAsMiller(int exitCode, string output, string error, params string[] arguments) =>
        Assert.AreEqual((exitCode, output, error), FakeMillerSystem.RunWith(new FakeMillerSystem(), Input, arguments));

    /// <summary>A file of a verb before the failure gets every record of the batch, whichever text could not be made (ADR-0255).</summary>
    [TestMethod]
    [DataRow(FirstRecord, DataError, "--ojson", "tee", "--odkvp", "out", "then", "put", AbsentAtSecond)]
    [DataRow("", CodingError, "tee", "out", "then", "put", AbsentAtSecond, "then", "sort", "-f", "c")]
    public void Run_TeeBeforeTheFailure_WritesItsFileWhole(string output, string error, params string[] arguments)
    {
        FakeMillerSystem system = new();

        Assert.AreEqual((1, output, error), FakeMillerSystem.RunWith(system, Input, arguments));
        Assert.AreEqual(Input, system.Files.Files["out"]);
    }

    /// <summary>mlr's text for the map or array ends the program, before the file has anything.</summary>
    [TestMethod]
    [DataRow("put", AbsentAtSecond, "then", "tee", "out")]
    [DataRow("put", "-q", AbsentAtSecond + "tee > \"out\", $*")]
    public void Run_TeeOfTheRecordItself_EndsTheRunWithNothingWritten(params string[] arguments)
    {
        FakeMillerSystem system = new();

        Assert.AreEqual((1, string.Empty, CodingError), FakeMillerSystem.RunWith(system, Input, arguments));
        Assert.AreEqual(string.Empty, system.Files.Files.GetValueOrDefault("out", string.Empty));
    }

    /// <summary>Of mlr's ends, which differ from run to run, the one where both writers get to say what is wrong.</summary>
    [TestMethod]
    public void Run_TeeAndWriterFailOnTheSameRecord_LeavesTheListOpen() => Assert.AreEqual(
        (1, FirstRecord, CodingError + DataError),
        FakeMillerSystem.RunWith(new FakeMillerSystem(), Input, "--ojson", "put", AbsentAtSecond, "then", "tee", "out"));

    /// <summary>mlr takes every record that holds an absent in a map or an array for the same one.</summary>
    [TestMethod]
    public void Run_UniqOfWholeRecords_TakesThemForOne() => Assert.AreEqual(
        (0, "a=1,c.1=(absent)\n", string.Empty),
        FakeMillerSystem.RunWith(new FakeMillerSystem(), Input, "put", "$c=[$nosuch]", "then", "uniq", "-a"));
}
