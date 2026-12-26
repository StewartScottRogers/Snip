using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Formats.Yaml.Input;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.TopLevelLists;

/// <summary>What the readers of JSON and YAML say of a top-level list through <see cref="IListReadingRecordReader"/>.</summary>
[TestClass]
public sealed class ListReadingRecordReaderTests
{
    [TestMethod]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n")]
    [DataRow("jsonl", "{\"a\":1}\n{\"a\":[2]}\n")]
    [DataRow("yaml", "a: 1\n---\na: [2]\n")]
    public void HasReadList_RecordsOutsideAList_IsFalse(string format, string text)
    {
        IListReadingRecordReader reader = Reader(format);

        Assert.HasCount(2, Read(reader, text));

        Assert.IsFalse(reader.HasReadList);
    }

    [TestMethod]
    [DataRow("json", "[{\"a\":1},{\"a\":2}]")]
    [DataRow("jsonl", "[{\"a\":1},{\"a\":2}]")]
    [DataRow("yaml", "- a: 1\n- a: 2\n")]
    public void HasReadList_List_IsTrueFromItsFirstRecord(string format, string text)
    {
        IListReadingRecordReader reader = Reader(format);

        List<bool> seen = [.. Read(reader, text).Select(_ => reader.HasReadList)];

        CollectionAssert.AreEqual(new[] { true, true }, seen);
    }

    [TestMethod]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n{\"a\":3}\n4")]
    [DataRow("jsonl", "{\"a\":1}\n[{\"a\":2},{\"a\":3},4]")]
    [DataRow("yaml", "a: 1\n---\na: 2\n---\na: 3\n---\n4\n")]
    public void LostRecordCount_InputEndsInAnError_IsTheBatchInHand(string format, string text)
    {
        IListReadingRecordReader reader = Reader(format, recordsPerBatch: 2);
        int given = 0;

        Assert.ThrowsExactly<MillerFormatException>(() =>
        {
            foreach (MillerMap _ in Read(reader, text))
            {
                given++;
            }
        });

        Assert.AreEqual((2, 1), (given, reader.LostRecordCount));
    }

    [TestMethod]
    [DataRow("json", "{\"a\":1}\n{\"a\":2}\n{\"a\":3}\n")]
    [DataRow("jsonl", "{\"a\":1}\n{\"a\":2}\n{\"a\":3}\n")]
    [DataRow("yaml", "a: 1\n---\na: 2\n---\na: 3\n")]
    public void LostRecordCount_InputWithoutAnError_IsNone(string format, string text)
    {
        IListReadingRecordReader reader = Reader(format, recordsPerBatch: 2);

        List<int> seen = [.. Read(reader, text).Select(_ => reader.LostRecordCount)];

        CollectionAssert.AreEqual(new[] { 0, 0, 0 }, seen);
        Assert.AreEqual(0, reader.LostRecordCount);
    }

    private static IListReadingRecordReader Reader(string format, long recordsPerBatch = 1)
    {
        RecordReaderOptions options = new() { RecordsPerBatch = recordsPerBatch };
        return format switch
        {
            "json" => new JsonRecordReader(options, new JsonListInput()),
            "jsonl" => new JsonLinesRecordReader(options),
            _ => new YamlRecordReader(recordsPerBatch),
        };
    }

    private static IEnumerable<MillerMap> Read(IRecordReader reader, string text)
    {
        using StreamReader input = new(new MemoryStream(Encoding.UTF8.GetBytes(text)));
        foreach (MillerMap record in reader.ReadRecords(input, TextWriter.Null))
        {
            yield return record;
        }
    }
}
