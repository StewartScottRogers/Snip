using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class JsonStringifyVerbTests
{
    [TestMethod]
    [DataRow(new string[0], """{"a": "{\"x\": [1, {\"y\": 2}]}", "b": "[1, 2]", "c": "\"s\"", "d": "1.50", "e": "null"}""", DisplayName = "one line")]
    [DataRow(new[] { "--jvstack", "-f", "a,b" }, """{"a": "{\n  \"x\": [\n    1,\n    {\n      \"y\": 2\n    }\n  ]\n}", "b": "[1, 2]", "c": "s", "d": 1.50, "e": null}""", DisplayName = "several lines, named fields")]
    [DataRow(new[] { "--jvstack", "--no-jvstack", "-f", "a" }, """{"a": "{\"x\": [1, {\"y\": 2}]}", "b": [1, 2], "c": "s", "d": 1.50, "e": null}""", DisplayName = "the last flag wins")]
    public void Run_Value_BecomesItsJsonText(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(JsonStringifyVerb.Entry), """{"a":{"x":[1,{"y":2}]},"b":[1,2],"c":"s","d":1.50,"e":null}""", flags));

    [TestMethod]
    public void Run_StackedTextOfADeepList_ThrowsBeforeItIsMade()
    {
        MillerValue nested = MillerValue.FromArray([]);
        for (int level = 1; level < 100_000; level++)
        {
            nested = MillerValue.FromArray([nested]);
        }

        MillerMap record = new();
        record.Put("a", nested);

        MillerTextTooLongException exception = Assert.ThrowsExactly<MillerTextTooLongException>(
            () => new VerbTestRun(JsonStringifyVerb.Entry).RunOn([record], "--jvstack").Count());

        Assert.AreEqual("mlr: a deeply nested value's JSON text would be 20000000000 characters, which is too long.", exception.Message);
    }

    [TestMethod]
    public void Run_AbsentInside_IsAnError()
    {
        IRecordTransformer transformer = new VerbTestRun(JsonStringifyVerb.Entry).Parse().Construct(new VerbTestRun(JsonStringifyVerb.Entry).Surroundings());
        MillerMap record = new();
        record.Put("a", MillerValue.FromArray([MillerValue.Absent]));
        RecordListSink sink = new();

        transformer.TransformRecord(record, new RecordContext { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 }, sink);

        Assert.AreEqual(MillerValueKind.Error, sink.Records.Single().Get("a").Kind);
    }
}
