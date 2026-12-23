using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Summaries;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class DescribeVerbTests
{
    private static readonly string[] Records =
    [
        """{"a": 3, "b": "x", "n": null}""",
        """{"a": 16, "m": {"q": 1}}""",
        """{"a": "", "b": true, "m": {"q": 1}, "arr": [1, {"z": 2}]}""",
        """{"a": 4.10, "b": "y", "c": 7, "arr": []}""",
        """{"a": 4.1, "m": 5, "b": "true"}""",
    ];

    [TestMethod]
    public void Run_NoFlags_DescribesEachField() =>
        Assert.AreSequenceEqual(
            new[]
            {
                """{"field_name": "a", "types": {"int": 2, "empty": 1, "float": 2}, "count": 5, "null_count": 1, "distinct_count": 5, "min": 3, "max": "", "values": [3, 16, "", 4.10, 4.1]}""",
                """{"field_name": "b", "types": {"string": 3, "bool": 1}, "count": 4, "null_count": 0, "distinct_count": 3, "min": true, "max": "y", "values": ["x", true, "y"]}""",
                """{"field_name": "n", "types": {"null": 1}, "count": 1, "null_count": 1, "distinct_count": 1, "min": null, "max": "", "values": [null]}""",
                """{"field_name": "m", "types": {"map": 2, "int": 1}, "count": 3, "null_count": 0, "distinct_count": 2, "min": 5, "max": 5, "values": [{"q": 1}, 5]}""",
                """{"field_name": "arr", "types": {"array": 2}, "count": 2, "null_count": 0, "distinct_count": 2, "min": "", "max": "", "values": [[1, {"z": 2}], []]}""",
                """{"field_name": "c", "types": {"int": 1}, "count": 1, "null_count": 0, "distinct_count": 1, "min": 7, "max": 7, "values": [7]}""",
            },
            Run());

    [TestMethod]
    [DataRow("-n", "3", "b,n,m,arr,c")]
    [DataRow("--max-values", "1", "n,c")]
    [DataRow("-n", "0", "")]
    public void Run_MaximumValues_ListsTheValuesOfFieldsWithNoMore(string flag, string maximum, string expectedFields)
    {
        IEnumerable<string> fieldsWithValues = Run(flag, maximum)
            .Where(record => record.Contains("\"values\"", StringComparison.Ordinal))
            .Select(record => record.Split('"')[3]);

        Assert.AreEqual(expectedFields, string.Join(',', fieldsWithValues));
    }

    [TestMethod]
    [DataRow("-n", "-1", "mlr describe: option \"-n\" requires a non-negative value\n")]
    [DataRow("--max-values", "-1", "mlr describe: option \"--max-values\" requires a non-negative value\n")]
    [DataRow("-n", "x", "mlr describe: could not scan flag \"x\" argument \"x\" as int\n")]
    public void Parse_BadMaximumValues_IsRefused(string flag, string value, string expected) =>
        Assert.AreEqual(expected, new VerbTestRun(DescribeVerb.Entry).Parse(flag, value).StandardError);

    /// <summary>Describes the records and gives each emitted record as one line of JSON.</summary>
    private static string[] Run(params string[] flags)
    {
        VerbTestRun run = new(DescribeVerb.Entry);
        VerbSurroundings surroundings = run.Surroundings();
        VerbBuiltInFunction parseJson = surroundings.FindFunction("json_parse", 1);
        VerbBuiltInFunction toJson = surroundings.FindFunction("json_stringify", 1);
        IRecordTransformer describe = run.Parse(flags).Construct(surroundings);
        RecordContext context = new() { RecordNumber = 0, FileRecordNumber = 0, FileName = "(stdin)", FileNumber = 1 };
        RecordListSink sink = new();
        foreach (string record in Records)
        {
            describe.TransformRecord(parseJson(MillerValue.FromString(record)).MapValue, context, sink);
        }

        describe.EndOfStream(context, sink);
        return [.. sink.Records.Select(record => toJson(MillerValue.FromMap(record)).OutputText)];
    }
}
