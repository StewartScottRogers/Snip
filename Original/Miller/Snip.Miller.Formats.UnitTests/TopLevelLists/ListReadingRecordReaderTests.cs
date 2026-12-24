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

    private static IListReadingRecordReader Reader(string format) => format switch
    {
        "json" => new JsonRecordReader(new RecordReaderOptions(), new JsonListInput()),
        "jsonl" => new JsonLinesRecordReader(new RecordReaderOptions()),
        _ => new YamlRecordReader(1),
    };

    private static IEnumerable<MillerMap> Read(IRecordReader reader, string text)
    {
        using StreamReader input = new(new MemoryStream(Encoding.UTF8.GetBytes(text)));
        foreach (MillerMap record in reader.ReadRecords(input, TextWriter.Null))
        {
            yield return record;
        }
    }
}
