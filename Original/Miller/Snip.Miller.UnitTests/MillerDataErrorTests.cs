using System.Text;

namespace Snip.Miller;

/// <summary>
/// <c>-x</c> and <c>MLR_FAIL_ON_DATA_ERROR</c> through <c>snip data</c>: where a run ends at a field that holds an error, and what is
/// written before. Every expectation was measured from the pinned mlr 6.24.0.
/// </summary>
[TestClass]
public sealed class MillerDataErrorTests
{
    private const string Input = "a=1\na=2\na=3\n";
    private const string Reason = "abs: unacceptable type string with value \"x\"\n";
    private const string Exiting = "mlr: exiting due to data error\n";

    [TestMethod]
    public void Run_WithoutX_WritesTheErrorValue() =>
        Assert.AreEqual((0, "a=1,c=(error)\n", string.Empty), RunOn("a=1\n", "put", "$c=abs(\"x\")"));

    [TestMethod]
    [DataRow("$c=abs(\"x\")", "c: ")]
    [DataRow("$*={\"q\":abs(\"x\")}", "q: ")]
    [DataRow("$c={\"d\":abs(\"x\")}", "c.d: ")]
    [DataRow("e=abs(\"x\");$c=e", "c: ")]
    public void Run_FieldHoldsAnErrorAtTheFirstRecord_WritesNoRecord(string program, string field) =>
        Assert.AreEqual((1, string.Empty, DataError(1) + "mlr: field " + field + Reason + Exiting), RunOn(Input, "-x", "put", program));

    [TestMethod]
    [DataRow("@c=abs(\"x\")")]
    [DataRow("c=abs(\"x\")")]
    [DataRow("$c=abs(\"x\");unset $c")]
    [DataRow("$c=\"(error)\";unset $c")]
    public void Run_ErrorThatNoFieldHolds_IsNoDataError(string program) =>
        Assert.AreEqual((0, Input, string.Empty), RunOn(Input, "-x", "put", program));

    [TestMethod]
    public void Run_SeveralFieldsHoldErrors_NamesEachWithItsPlace() =>
        Assert.AreEqual(
            (1, "a=1\n", DataError(2) + "mlr: field b: +: unacceptable types int, string with values 2, \"y\"\n" + DataError(2) + "mlr: field c: " + Reason + Exiting),
            RunOn(Input, "-x", "put", "NR==2{$b=$a+\"y\";$c=abs(\"x\")}"));

    /// <summary>A function whose reason snip does not have yet stops the run all the same.</summary>
    [TestMethod]
    public void Run_ErrorWithoutAReason_NamesTheFieldAlone() =>
        Assert.AreEqual((1, string.Empty, DataError(1) + "mlr: field c\n" + Exiting), RunOn(Input, "-x", "put", "$c=strptime(\"x\",\"%Y\")"));

    [TestMethod]
    [DataRow("1", 1)]
    [DataRow("", 0)]
    public void Run_Variable_AsksForTheSame(string value, int exitCode)
    {
        FakeMillerSystem system = new();
        system.Variables["MLR_FAIL_ON_DATA_ERROR"] = value;

        Assert.AreEqual(exitCode, FakeMillerSystem.RunWith(system, Input, "put", "$c=abs(\"x\")").ExitCode);
    }

    /// <summary>A map in JSON output is written as one, and mlr looks at a record's own fields alone.</summary>
    [TestMethod]
    public void Run_ErrorInsideAMapWrittenAsJson_IsWritten() =>
        Assert.AreEqual((0, "[\n{\n  \"a\": 1,\n  \"c\": {\n    \"d\": (error)\n  }\n}\n]\n", string.Empty), RunOn("a=1\n", "-x", "--ojson", "put", "$c={\"d\":abs(\"x\")}"));

    /// <summary>mlr writes the bracket and the records before the failure, and nothing that closes them.</summary>
    [TestMethod]
    public void Run_JsonOutput_EndsAfterTheRecordBefore() =>
        Assert.AreEqual((1, "[\n{\n  \"a\": 1\n}", DataError(2) + "mlr: field c: " + Reason + Exiting), RunOn(Input, "-x", "--ojson", "put", "NR==2{$c=abs(\"x\")}"));

    /// <summary>Printed text keeps its place among the records, so what comes after the failure is not written.</summary>
    [TestMethod]
    public void Run_PrintBesideTheFailure_IsWrittenOnlyUpToIt() =>
        Assert.AreEqual((1, "1\na=1\n2\n", DataError(2) + "mlr: field c: " + Reason + Exiting), RunOn(Input, "-x", "put", "print NR;NR==2{$c=abs(\"x\")}"));

    [TestMethod]
    public void Run_VerbThatHoldsRecords_NamesTheRecordsOwnPlace() =>
        Assert.AreEqual((1, "a=3\n", DataError(2) + "mlr: field c: " + Reason + Exiting), RunOn(Input, "-x", "put", "NR==2{$c=abs(\"x\")}", "then", "tac"));

    /// <summary>mlr reads 500 records at a time: the rest of the failing batch still goes through the verbs, and no later one.</summary>
    [TestMethod]
    [DataRow(3, "last\n", DisplayName = "in the last batch the end block runs")]
    [DataRow(1200, "", DisplayName = "in an earlier batch it does not")]
    public void Run_RecordsAfterTheFailure_GoThroughTheVerbsToTheEndOfTheBatch(int records, string last)
    {
        StringBuilder input = new();
        for (int number = 1; number <= records; number++)
        {
            input.Append("a=1\n");
        }

        string seen = records == 3 ? "3\n" : "3\n500\n";
        Assert.AreEqual(
            (1, "a=1\n", seen + last + DataError(2) + "mlr: field c: " + Reason + Exiting),
            RunOn(input.ToString(), "-x", "put", "NR==2{$c=abs(\"x\")} NR==3||NR%500==0{eprint NR} end{eprint \"last\"}"));
    }

    /// <summary>The verbs' files get every record of the batch, as they do when a later verb fails (ADR-0255).</summary>
    [TestMethod]
    public void Run_TeeBeforeTheFailure_WritesItsFileWhole()
    {
        FakeMillerSystem system = new();

        (int, string, string) result = FakeMillerSystem.RunWith(system, Input, "-x", "tee", "out", "then", "put", "NR==2{$c=abs(\"x\")}");

        Assert.AreEqual((1, "a=1\n", DataError(2) + "mlr: field c: " + Reason + Exiting), result);
        Assert.AreEqual(Input, system.Files.Files["out"]);
    }

    [TestMethod]
    public void Run_InPlace_LeavesTheFile()
    {
        FakeMillerSystem system = new();

        (int exitCode, string output, string error) = FakeMillerSystem.RunWith(system, string.Empty, "-I", "--csv", "-x", "put", "NR==2{$c=abs(\"x\")}", "in.csv");

        Assert.AreEqual((1, string.Empty), (exitCode, output));
        StringAssert.Contains(error, "mlr: field c: " + Reason + Exiting);
        Assert.AreEqual(FakeMillerSystem.InCsv, system.Files.Files["in.csv"]);
    }

    /// <summary>The flag of <c>filter</c> and <c>put</c> that has the same letter keeps the records whose condition is false.</summary>
    [TestMethod]
    public void Run_XOfTheVerb_IsTheOtherOption() => Assert.AreEqual((0, "a=1\na=3\n", string.Empty), RunOn(Input, "filter", "-x", "$a==2"));

    private static string DataError(int record) => $"mlr: data error at NR={record} FNR={record} FILENAME=(stdin)\n";

    private static (int ExitCode, string Output, string Error) RunOn(string input, params string[] arguments) =>
        FakeMillerSystem.RunWith(new FakeMillerSystem(), input, arguments);
}
