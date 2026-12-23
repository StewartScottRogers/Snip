using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Output;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --oyaml [--no-yarray] cat</c>.</summary>
[TestClass]
public sealed class YamlRecordWriterTests
{
    private const string Input = "{\"a\":1,\"b\":{\"c\":2,\"d\":[3,{\"e\":4,\"f\":[5,[6,7],[]]},{}]},\"k\\nl\":{\"m\":1},\"n\":[\" x\\ny\",[[\"\\nz\"]]]}{}{\"a\":null}";

    [TestMethod]
    public void WriteRecord_ListWrap_WritesOneListAtTheEndOfTheStream()
    {
        const string expected =
            "- a: 1\n  b:\n    c: 2\n    d:\n        - 3\n        - e: 4\n          f:\n            - 5\n            - - 6\n              - 7\n            - []\n        - {}\n"
            + "  ? |-\n    k\n    l\n  : m: 1\n  \"n\":\n    - |4-\n       x\n      y\n    - - - |4-\n\n          z\n- {}\n- a: null\n";
        YamlRecordWriter writer = new(listWrap: true);
        using StringWriter beforeTheEnd = new();
        writer.WriteRecord(new MillerMap(), beforeTheEnd);

        Assert.AreEqual(expected, Write(listWrap: true, Input));
        Assert.AreEqual(string.Empty, beforeTheEnd.ToString());
    }

    [TestMethod]
    public void WriteRecord_NoListWrap_WritesADocumentForEachRecord()
    {
        const string expected =
            "a: 1\nb:\n    c: 2\n    d:\n        - 3\n        - e: 4\n          f:\n            - 5\n            - - 6\n              - 7\n            - []\n        - {}\n"
            + "? |-\n    k\n    l\n:   m: 1\n\"n\":\n    - |4-\n       x\n      y\n    - - - |4-\n\n          z\n---\n{}\n---\na: null\n";

        Assert.AreEqual(expected, Write(listWrap: false, Input));
    }

    [TestMethod]
    [DataRow(true, "[]\n")]
    [DataRow(false, "")]
    public void EndOfStream_NoRecords_WritesAnEmptyListOnlyWithListWrap(bool listWrap, string expected) =>
        Assert.AreEqual(expected, Write(listWrap, string.Empty));

    [TestMethod]
    [DataRow(true, "")]
    [DataRow(false, "b: 1\n---\n")]
    public void WriteRecord_TextMlrCannotWrite_ThrowsAfterWhatMlrWroteBeforeIt(bool listWrap, string expected)
    {
        YamlRecordWriter writer = new(listWrap);
        using StringWriter output = new();
        writer.WriteRecord(RecordOf("b", MillerValue.FromInt(1)), output);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => writer.WriteRecord(RecordOf("a", MillerValue.FromString("\tx\ny")), output));

        Assert.AreEqual("mlr: yaml: line 2: found a tab character where an indentation space is expected\nmlr: exiting due to data error", error.Message);
        Assert.AreEqual(expected, output.ToString());
    }

    /// <summary>Not measured: the emitter must not use the thread's stack for nesting, whose end would stop the process.</summary>
    [TestMethod]
    public void WriteRecord_VeryDeepArrays_WritesThemAll()
    {
        const int depth = 200_000;
        MillerValue nested = MillerValue.FromInt(1);
        for (int level = 0; level < depth; level++)
        {
            nested = MillerValue.FromArray([nested]);
        }

        YamlRecordWriter writer = new(listWrap: false);
        using StringWriter output = new();
        writer.WriteRecord(RecordOf("a", nested), output);

        Assert.AreEqual(new StringBuilder("a:\n    ").Insert("a:\n    ".Length, "- ", depth).Append("1\n").ToString(), output.ToString());
    }

    [TestMethod]
    public void WriteRecordAndEndOfStream_NullArguments_Throw()
    {
        YamlRecordWriter writer = new(listWrap: true);
        using StringWriter output = new();

        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(null!, output));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.WriteRecord(new MillerMap(), null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => writer.EndOfStream(null!));
    }

    private static MillerMap RecordOf(string key, MillerValue value)
    {
        MillerMap record = new();
        record.Put(key, value);
        return record;
    }

    private static string Write(bool listWrap, string input) =>
        RoundTrip.Run(new JsonRecordReader(new RecordReaderOptions(), new JsonListInput()), new YamlRecordWriter(listWrap), input).Records;
}
