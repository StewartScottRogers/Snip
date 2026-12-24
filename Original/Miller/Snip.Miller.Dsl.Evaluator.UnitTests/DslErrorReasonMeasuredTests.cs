using Snip.Miller.Dsl.Evaluator.Verbs;

namespace Snip.Miller.Dsl.Evaluator;

/// <summary>
/// The reasons of the errors the evaluator itself makes, measured with <c>mlr -x put '$y = ...'</c> of the pinned mlr 6.24.0: an index, a
/// slice, a position, <c>ENV[...]</c>, a condition and a user's function.
/// </summary>
[TestClass]
public sealed class DslErrorReasonMeasuredTests
{
    [TestMethod]
    [DataRow("$[[1.5]]", "$[[...]]: unacceptable value 1.5 with type float; needed type int")]
    [DataRow("$[[[\"x\"]]]", "$[[...]]: unacceptable value \"x\" with type string; needed type int")]
    [DataRow("[1,2][[\"a\"]]", "$[[...]]: unacceptable value \"a\" with type string; needed type int")]
    [DataRow("ENV[3]", "ENV[]: unacceptable type int with value 3")]
    [DataRow("3[1:2]", "cannot slice base value 3 with non-array type int")]
    [DataRow("[1,2][\"a\":2]", "array/map/slice lower index: unacceptable value \"a\" with type string; needed type int or empty")]
    [DataRow("[1,2][1:\"b\"]", "array/map/slice upper index: unacceptable value \"b\" with type string; needed type int or empty")]
    [DataRow("3[1]", "cannot index base value 3 of type int, which is not array, map, or string")]
    [DataRow("[1,2][\"a\"]", "array [] index: unacceptable value \"a\" with type string; needed type int")]
    [DataRow("\"abc\"[\"x\"]", "unacceptable non-int index value \"x\" of type string on base value \"abc\"")]
    [DataRow("\"abc\"[7]", "cannot index base string \"abc\" of length 3 with out-of-bounds index 7")]
    [DataRow("{\"a\":1}[1.5]", "record/map indices must be string, int, or array thereof; got float")]
    [DataRow("{\"a\":1}[[\"a\",\"b\"]]", "cannot multi-index non-map")]
    [DataRow("3 ? 4 : 5", "?:: unacceptable value 3 with type int; needed type boolean")]
    public void Assignment_Error_HasMlrsReason(string expression, string expected) => Assert.AreEqual(expected, ReasonOf("$y = " + expression));

    /// <summary>A statement that fails in a function's body ends the call, whose value is an error with that failure's text.</summary>
    [TestMethod]
    public void Assignment_FunctionWhoseBodyFails_HasTheFailuresText() =>
        Assert.AreEqual("zero indices are not supported. Indices are 1-up", ReasonOf("func f(x) { $z = [1]; $z[0] = 3; return 1 } $y = f(2)"));

    private static string? ReasonOf(string program)
    {
        using MillerErrorReasons reasons = MillerErrorReasons.StartRun();
        reasons.AreKept = true;
        DslVerb put = DslVerbs.All.Single(verb => verb.Name == "put");
        IRecordTransformer transformer = put.Parse(["put", program], 0, new DslTestEnvironment().Environment).Transformer!;
        MillerMap record = new();
        record.Put("a", MillerValue.FromInt(1));

        transformer.TransformRecord(record, new RecordContext { RecordNumber = 1, FileRecordNumber = 1, FileName = "in", FileNumber = 1 }, new RecordListSink());

        MillerValue written = record.Get("y");
        Assert.AreEqual(MillerValueKind.Error, written.Kind);
        return written.ErrorReason;
    }
}
