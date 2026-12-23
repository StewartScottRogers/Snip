using Snip.Miller.Formats.Json;
using Snip.Miller.Records;
using Snip.Miller.Verbs.Contracts;

namespace Snip.Miller.Verbs.Nesting;

/// <summary>Every expectation is measured from the pinned mlr 6.24.0.</summary>
[TestClass]
public sealed class JsonParseVerbTests
{
    private const string Texts = """{"a":"[1, 2]","b":"{\"x\":1}","c":"null","d":"","e":"[1,","f":{"x":[1,{"y":2}]},"g":true}""";

    [TestMethod]
    [DataRow(new string[0], """{"a": [1, 2], "b": {"x": 1}, "c": null, "d": (error), "e": (error), "f": {"x": [1, {"y": 2}]}, "g": true}""", DisplayName = "every field")]
    [DataRow(new[] { "-k" }, """{"a": [1, 2], "b": {"x": 1}, "c": null, "d": "", "e": "[1,", "f": {"x": [1, {"y": 2}]}, "g": true}""", DisplayName = "what is not JSON is kept")]
    [DataRow(new[] { "-f", "a,d,z" }, """{"a": [1, 2], "b": "{\"x\":1}", "c": "null", "d": (error), "e": "[1,", "f": {"x": [1, {"y": 2}]}, "g": true}""", DisplayName = "named fields")]
    public void Run_Text_BecomesTheValueItIs(string[] flags, string expected) =>
        Assert.AreEqual(expected, JsonVerbRun.Run(new VerbTestRun(JsonParseVerb.Entry), Texts, flags));

    /// <summary>A parser that called itself for each bracket would end the process in a stack overflow, which nothing can catch.</summary>
    [TestMethod]
    public void Run_HundredThousandOpeningBrackets_IsAnError() =>
        Assert.AreEqual("a=(error)\n", new VerbTestRun(JsonParseVerb.Entry).Run("a=" + new string('[', 100_000)));

    [TestMethod]
    public void Run_HundredThousandNestedArrays_AreParsedAndParsedAgain()
    {
        string nested = new string('[', 100_000) + new string(']', 100_000);
        MillerMap record = new();
        record.Put("a", MillerValue.FromString(nested));

        IRecordTransformer transformer = new VerbTestRun(JsonParseVerb.Entry).Parse().Construct(new VerbTestRun(JsonParseVerb.Entry).Surroundings());
        RecordListSink sink = new();
        RecordContext context = new() { RecordNumber = 1, FileRecordNumber = 1, FileName = "(stdin)", FileNumber = 1 };
        transformer.TransformRecord(record, context, sink);
        transformer.TransformRecord(sink.Records[0], context, sink);

        Assert.IsTrue(nested == JsonText.Write(sink.Records[1].Get("a"), multiLine: false), "The value was not the text it was parsed from.");
    }
}
