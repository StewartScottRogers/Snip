using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --ijson --odkvp [--flatsep S] cat</c>.</summary>
[TestClass]
public sealed class RecordFlattenerTests
{
    private const string Nested = """{"a":1,"b":{"x":2,"y":{"p":3,"q":[4,{"r":5},[]]}},"c":{},"d":[],"e":"{}","f":[1,[2,3]]}""";

    [TestMethod]
    [DataRow(".", "a=1,b.x=2,b.y.p=3,b.y.q.1=4,b.y.q.2.r=5,b.y.q.3=[],c={},d=[],e={},f.1=1,f.2.1=2,f.2.2=3\n")]
    [DataRow(":", "a=1,b:x=2,b:y:p=3,b:y:q:1=4,b:y:q:2:r=5,b:y:q:3=[],c={},d=[],e={},f:1=1,f:2:1=2,f:2:2=3\n")]
    [DataRow(";", "a=1,b;x=2,b;y;p=3,b;y;q;1=4,b;y;q;2;r=5,b;y;q;3=[],c={},d=[],e={},f;1=1,f;2;1=2,f;2;2=3\n")]
    public void Flatten_NestedMapsAndArrays_JoinsKeysWithSeparatorAndWritesEmptyOnesAsBraces(string separator, string expected)
    {
        Assert.AreEqual(expected, FlattenToDkvp(Nested, separator));
    }

    [TestMethod]
    [DataRow("ab", "aabb=1\n")]
    [DataRow("", "ab=1\n")]
    public void Flatten_MultiCharacterOrEmptySeparator_JoinsWithItAsIs(string separator, string expected)
    {
        Assert.AreEqual(expected, FlattenToDkvp("""{"a":{"b":1}}""", separator));
    }

    [TestMethod]
    [DataRow("""{"a":{"b":1},"a.b":2,"c":3}""", "a.b=2,c=3\n")]
    [DataRow("""{"a.b":2,"a":{"b":1}}""", "a.b=1\n")]
    public void Flatten_FlattenedNameAlreadyTaken_LaterFieldReplacesEarlierInItsPlace(string json, string expected)
    {
        Assert.AreEqual(expected, FlattenToDkvp(json, "."));
    }

    [TestMethod]
    public void Flatten_NoMapOrArray_ReturnsRecordItself()
    {
        MillerMap record = new();
        record.Put("a", MillerValue.FromInt(1));

        Assert.AreSame(record, RecordFlattener.Flatten(record, "."));
    }

    [TestMethod]
    public void Flatten_NestedRecord_LeavesInputUnchanged()
    {
        MillerMap inner = new();
        inner.Put("x", MillerValue.FromInt(1));
        MillerMap record = new();
        record.Put("a", MillerValue.FromMap(inner));

        MillerMap flattened = RecordFlattener.Flatten(record, ".");

        CollectionAssert.AreEqual(new[] { "a.x" }, flattened.Names.ToArray());
        Assert.AreEqual(MillerValueKind.Map, record.Get("a").Kind);
    }

    [TestMethod]
    public void Flatten_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordFlattener.Flatten(null!, "."));
        Assert.ThrowsExactly<ArgumentNullException>(() => RecordFlattener.Flatten(new MillerMap(), null!));
    }

    private static string FlattenToDkvp(string json, string separator)
    {
        JsonRecordReader reader = new(new RecordReaderOptions(), new JsonListInput());
        DkvpRecordWriter writer = new(new RecordWriterOptions());
        using StringReader input = new(json);
        using StringWriter output = new();
        foreach (MillerMap record in reader.ReadRecords(input, TextWriter.Null))
        {
            writer.WriteRecord(RecordFlattener.Flatten(record, separator), output);
        }

        writer.EndOfStream(output);
        return output.ToString();
    }
}
