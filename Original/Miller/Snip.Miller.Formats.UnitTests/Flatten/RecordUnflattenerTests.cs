using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Dkvp;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Flatten;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --idkvp --ojsonl [--flatsep S] cat</c>.</summary>
[TestClass]
public sealed class RecordUnflattenerTests
{
    private const string Warning = "mlr: field name \"{0}\" contains separator \".\" but cannot be auto-unflattened; treating as a literal string. Use --no-auto-unflatten to suppress this warning.\n";

    [TestMethod]
    [DataRow("a=1,b.x=2,b.y.p=3,b.y.q.1=4,b.y.q.2.r=5,b.y.q.3=[]", """{"a": 1, "b": {"x": 2, "y": {"p": 3, "q": [4, {"r": 5}, []]}}}""")]
    [DataRow("a=1,a.b=2", """{"a": {"b": 2}}""")]
    [DataRow("a.b=2,a=1", """{"a": 1}""")]
    [DataRow("a.b=2,c=3,a.c=1", """{"a": {"b": 2, "c": 1}, "c": 3}""")]
    [DataRow("x.1=a,x.1.y=b", """{"x": [{"y": "b"}]}""")]
    [DataRow("x.1.y=b,x.1=a", """{"x": ["a"]}""")]
    [DataRow("x.1=a,x.2=b,x.3.1=c,x.3.2=d", """{"x": ["a", "b", ["c", "d"]]}""")]
    [DataRow("x.1=a,x.01=b", """{"x": {"1": "a", "01": "b"}}""")]
    [DataRow("a.2=x,a.1=y,a.1.z=w", """{"a": {"2": "x", "1": {"z": "w"}}}""")]
    [DataRow("a.1=p,a.2=q,b=3,a.3=r", """{"a": ["p", "q", "r"], "b": 3}""")]
    public void Unflatten_SeparatedNames_NestsThemAndTurnsKeysFromOneIntoArrays(string dkvp, string expected)
    {
        Assert.AreEqual(expected + "\n", UnflattenToJsonLines(dkvp, ".", TextWriter.Null));
    }

    /// <summary>Measured: <c>mlr --ijsonl --ojsonl unflatten</c> on <c>{"a.b":[{"1":5,"2":{"1":6}},7]}</c>.</summary>
    [TestMethod]
    public void Unflatten_NumberedMapInsideAnArray_BecomesAnArray()
    {
        using StringReader input = new("""{"a.b":[{"1":5,"2":{"1":6}},7]}""");
        MillerMap record = new JsonLinesRecordReader(new RecordReaderOptions()).ReadRecords(input, TextWriter.Null).Single();
        using StringWriter output = new();

        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(new RecordUnflattener(".", TextWriter.Null).Unflatten(record), output);

        Assert.AreEqual("""{"a": {"b": [[5, [6]], 7]}}""" + "\n", output.ToString());
    }

    /// <summary>Measured at a pseudo-terminal: the warning shows the name as Go quotes it, so its control characters never reach standard error.</summary>
    [TestMethod]
    public void Unflatten_NameWithControlCharacters_WarnsWithTheNameQuotedAsGoDoes()
    {
        using StringWriter warnings = new();

        UnflattenToJsonLines("a\u001b]0;x\u0007\u009b..b\"=1", ".", warnings);

        Assert.AreEqual(Warning.Replace("{0}", "a\\x1b]0;x\\a\\u009b..b\\\"", StringComparison.Ordinal), warnings.ToString());
    }

    [TestMethod]
    [DataRow("c={},d=[]", """{"c": {}, "d": []}""")]
    [DataRow("x.1=a,y.1.1=[]", """{"x": ["a"], "y": [[[]]]}""")]
    [DataRow("a.1=[],a.2={}", """{"a": [[], {}]}""")]
    [DataRow("a=[],a.1=x", """{"a": []}""")]
    [DataRow("a={},a.b=1", """{"a": {"b": 1}}""")]
    [DataRow("a.b=1,a={}", """{"a": {}}""")]
    public void Unflatten_EmptyMapAndArrayText_BecomesEmptyMapAndArray(string dkvp, string expected)
    {
        Assert.AreEqual(expected + "\n", UnflattenToJsonLines(dkvp, ".", TextWriter.Null));
    }

    [TestMethod]
    [DataRow(":", "a:b=1,c.d=2,e={}", """{"a": {"b": 1}, "c.d": 2, "e": {}}""")]
    [DataRow("", "ab=1,c=2", """{"a": {"b": 1}, "c": 2}""")]
    [DataRow("", "=5,ab=1", """{"": 5, "a": {"b": 1}}""")] // mlr 6.24.0 stops with "Internal coding error" on the empty name; Snip keeps it.
    public void Unflatten_Flatsep_SplitsNamesOnIt(string separator, string dkvp, string expected)
    {
        Assert.AreEqual(expected + "\n", UnflattenToJsonLines(dkvp, separator, TextWriter.Null));
    }

    [TestMethod]
    public void Unflatten_NameSplittingIntoEmptyKey_KeepsNameAndWarnsOncePerName()
    {
        using StringWriter warnings = new();

        string records = UnflattenToJsonLines(".j=1\n.j=2,x.=3,l..m={},.=4", ".", warnings);

        Assert.AreEqual("{\".j\": 1}\n{\".j\": 2, \"x.\": 3, \"l..m\": {}, \".\": 4}\n", records);
        string expected = string.Concat(new[] { ".j", "x.", "l..m", "." }.Select(name => string.Format(Warning, name)));
        Assert.AreEqual(expected, warnings.ToString());
    }

    [TestMethod]
    public void Unflatten_ComputedValues_PutsIntoExistingMapsSkipsArraysAndLeavesInputUnchanged()
    {
        // mlr --idkvp --ojsonl put '$a=[1,2]; ${a.1}=5; $c={"1":"q"}; ${c.2}="r"; $d=7; ${d.1}=1; $e="[]"'
        // gives {"x": 1, "a": [1, 2], "c": ["q", "r"], "d": [1], "e": []}.
        MillerMap existing = new();
        existing.Put("1", MillerValue.FromString("q"));
        MillerMap record = new();
        record.Put("x", MillerValue.FromInt(1));
        record.Put("a", MillerValue.FromArray([MillerValue.FromInt(1), MillerValue.FromInt(2)]));
        record.Put("a.1", MillerValue.FromInt(5));
        record.Put("c", MillerValue.FromMap(existing));
        record.Put("c.2", MillerValue.FromString("r"));
        record.Put("d", MillerValue.FromInt(7));
        record.Put("d.1", MillerValue.FromInt(1));
        record.Put("e", MillerValue.FromString("[]"));

        MillerMap unflattened = new RecordUnflattener(".", TextWriter.Null).Unflatten(record);

        Assert.AreEqual("{\"x\": 1, \"a\": [1, 2], \"c\": [\"q\", \"r\"], \"d\": [1], \"e\": []}\n", WriteJsonLines([unflattened]));
        Assert.AreEqual(1, existing.Count);
    }

    [TestMethod]
    public void Unflatten_UntouchedMapNumberedFromOne_StaysMap()
    {
        // mlr --ojsonl put '$c={"1":"q"};${d.1}=2' gives {"x": 1, "c": {"1": "q"}, "d": [2]}.
        MillerMap existing = new();
        existing.Put("1", MillerValue.FromString("q"));
        MillerMap record = new();
        record.Put("c", MillerValue.FromMap(existing));
        record.Put("d.1", MillerValue.FromInt(2));

        MillerMap unflattened = new RecordUnflattener(".", TextWriter.Null).Unflatten(record);

        Assert.AreEqual("{\"c\": {\"1\": \"q\"}, \"d\": [2]}\n", WriteJsonLines([unflattened]));
    }

    [TestMethod]
    public void Unflatten_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new RecordUnflattener(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => new RecordUnflattener(".", null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => new RecordUnflattener(".", TextWriter.Null).Unflatten(null!));
    }

    private static string UnflattenToJsonLines(string dkvp, string separator, TextWriter warnings)
    {
        DkvpRecordReader reader = new(new RecordReaderOptions());
        RecordUnflattener unflattener = new(separator, warnings);
        using StringReader input = new(dkvp);
        return WriteJsonLines(reader.ReadRecords(input, TextWriter.Null).Select(unflattener.Unflatten).ToList());
    }

    private static string WriteJsonLines(IReadOnlyList<MillerMap> records)
    {
        JsonLinesRecordWriter writer = new(quoteAll: false);
        using StringWriter output = new();
        foreach (MillerMap record in records)
        {
            writer.WriteRecord(record, output);
        }

        writer.EndOfStream(output);
        return output.ToString();
    }

    /// <summary>Measured: <c>mlr --ojsonl unflatten -f a</c>. Miller follows an empty key only as a path's last, in a map already there.</summary>
    [TestMethod]
    [DataRow("a.1=1,a.2=2,b.x=3,c={}", """{"a": [1, 2], "b.x": 3, "c": {}}""")]
    [DataRow("a=1,a.b=3", """{"a": {"b": 3}}""")]
    [DataRow("a.b=1,a.=2", """{"a": {"b": 1, "": 2}}""")]
    [DataRow("a.b.=5", """{"a": {}}""")]
    [DataRow("a.b=1,a..c=2", """{"a": {"b": 1}}""")]
    [DataRow("a=1,a..c=2", """{"a": 1}""")]
    [DataRow("a={},a.b.c.=2", """{"a": {"b": {}}}""")]
    [DataRow("a=[],a.1=2", """{"a": []}""")]
    [DataRow("a..c=2,a.b=1", """{"a": {"b": 1}}""")]
    public void UnflattenNamed_FirstKeyNamed_NestsAsFarAsMillerIndexes(string dkvp, string expected)
    {
        Assert.AreEqual(expected + "\n", UnflattenNamedToJsonLines(dkvp, ".", "a"));
    }

    /// <summary>Measured: with every field under a name lost, mlr stops with an internal coding error, as it does for an empty name and an empty separator.</summary>
    [TestMethod]
    [DataRow("a.=1,b=2", ".", "a", 249)]
    [DataRow("a..b=1", ".", "a", 249)]
    [DataRow("=1", "", "", 225)]
    public void UnflattenNamed_NothingToNest_IsMillersInternalCodingError(string dkvp, string separator, string firstKey, int line)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => UnflattenNamedToJsonLines(dkvp, separator, firstKey));

        Assert.AreEqual($"Internal coding error detected at file mlrmap_flatten_unflatten.go line {line}", exception.Message);
    }

    private static string UnflattenNamedToJsonLines(string dkvp, string separator, string firstKey)
    {
        using StringReader input = new(dkvp + "\n");
        MillerMap record = new DkvpRecordReader(new RecordReaderOptions()).ReadRecords(input, TextWriter.Null).Single();
        using StringWriter output = new();
        new JsonLinesRecordWriter(quoteAll: false).WriteRecord(new RecordUnflattener(separator, TextWriter.Null).UnflattenNamed(record, new HashSet<string> { firstKey }), output);
        return output.ToString();
    }
}
