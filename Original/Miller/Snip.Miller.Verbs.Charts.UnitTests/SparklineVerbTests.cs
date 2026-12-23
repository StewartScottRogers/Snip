using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Charts;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class SparklineVerbTests
{
    [TestMethod]
    [DataRow("a=1,b=2\nb=7\na=0x3\na=2.5\n", "a", "field=a,n=3,lo=1,hi=3,sparkline=\u2581\u2588\u2586\n", DisplayName = "records without the field are left out")]
    [DataRow("b=2\n", "b,b,c,", "field=b,n=2,lo=2,hi=2,sparkline=\u2581\u2581\nfield=b,n=2,lo=2,hi=2,sparkline=\u2581\u2581\nfield=c,n=0,sparkline=\nfield=,n=0,sparkline=\n", DisplayName = "a field named twice is collected twice")]
    [DataRow("a=1\na=\n", "a", "field=a,n=2,sparkline=(error)\n", DisplayName = "an empty value")]
    [DataRow("", "a", "field=a,n=0,sparkline=\n", DisplayName = "no records")]
    [DataRow("a=1\n", "", "", DisplayName = "no fields")]
    public void Run_Fields_GivesARecordEach(string input, string fieldNames, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SparklineVerb.Entry).Run(input, "-f", fieldNames));

    [TestMethod]
    [DataRow(1, double.NaN, "1 3 \u2581\u2581\u2588")]
    [DataRow(0, double.NaN, "NaN NaN \u2581\u2581\u2581")]
    [DataRow(1, double.PositiveInfinity, "1 +Inf \u2581\u2581\u2581")]
    [DataRow(1, double.NegativeInfinity, "-Inf 3 \u2581\u2581\u2581")]
    public void Run_FloatsThatAreNotFinite_DrawsAsMlr(int index, double replacement, string expected)
    {
        MillerValue[] values = [MillerValue.FromInt(1), MillerValue.FromInt(2), MillerValue.FromInt(3)];
        values[index] = MillerValue.FromFloat(replacement);

        MillerMap result = new VerbTestRun(SparklineVerb.Entry).RunOn(values.Select(RecordOf), "-f", "a").Single();

        Assert.AreEqual(expected, $"{result.Get("lo").OutputText} {result.Get("hi").OutputText} {result.Get("sparkline").OutputText}");
    }

    [TestMethod]
    public void Run_DeepValue_GivesAnError() =>
        Assert.AreSame(MillerValue.Error, new VerbTestRun(SparklineVerb.Entry).RunOn(VerbTestRun.DeepRecords(100_000), "-f", "a").Single().Get("sparkline"));

    [TestMethod]
    [DataRow(new string[0], "mlr sparkline: -f field names required\n")]
    [DataRow(new[] { "-f" }, "mlr sparkline: option \"-f\" missing argument(s)\n")]
    [DataRow(new[] { "-q" }, "mlr sparkline: option \"-q\" not recognized\n")]
    public void Parse_BadFlags_AreRefused(string[] flags, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(SparklineVerb.Entry).Parse(flags).StandardError);

    private static MillerMap RecordOf(MillerValue value)
    {
        MillerMap record = new();
        record.Put("a", value);
        return record;
    }
}
