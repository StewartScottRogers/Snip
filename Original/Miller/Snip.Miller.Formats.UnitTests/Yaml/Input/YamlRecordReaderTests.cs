using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.FormatCatalogue;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Each expected output and error was measured with mlr 6.24.0, <c>mlr --iyaml --ojsonl cat</c>, unless a test says the limit is Snip's own.</summary>
[TestClass]
public sealed class YamlRecordReaderTests
{
    // The library's own bomb shape: each list holds nine aliases of the one before.
    private static readonly string NineLevels = "a0: &a0 [x,x,x,x,x,x,x,x,x]\n"
        + string.Concat(Enumerable.Range(1, 8).Select(level => $"a{level}: &a{level} [{Repeat($"*a{level - 1}", 9, ",")}]\n"));

    private static string Repeat(string text, int count, string separator = "") => string.Join(separator, Enumerable.Repeat(text, count));

    private static string Read(TextReader input, long recordsPerBatch = 500)
    {
        using StringWriter output = new();
        JsonLinesRecordWriter writer = new(quoteAll: false);
        try
        {
            foreach (MillerMap record in new YamlRecordReader(recordsPerBatch).ReadRecords(input, TextWriter.Null))
            {
                writer.WriteRecord(record, output);
            }
        }
        catch (MillerFormatException exception)
        {
            output.Write(exception.Message);
        }

        return output.ToString();
    }

    private static string Read(string yaml, long recordsPerBatch = 500)
    {
        using StringReader input = new(yaml);
        return Read(input, recordsPerBatch);
    }

    [TestMethod]
    [DataRow("", "")]
    [DataRow("# c\n", "")]
    [DataRow("[]", "")]
    [DataRow("{}", "{}\n")]
    [DataRow("- a: 1\n- {b: 2}\n---\nc: 3\n...\n---\n- d: 4", "{\"a\": 1}\n{\"b\": 2}\n{\"c\": 3}\n{\"d\": 4}\n")]
    [DataRow("a: [1, {b: ~, c: {}, d: []}]\ne: \"\"\nf: \"x\\ty\"\n", "{\"a\": [1, {\"b\": null, \"c\": {}, \"d\": []}], \"e\": \"\", \"f\": \"x\\ty\"}\n")]
    [DataRow("? ~\n: 1\ntrue: 2\n2020-01-01: 3", "{\"<nil>\": 1, \"true\": 2, \"2020-01-01 00:00:00 +0000 UTC\": 3}\n")]
    [DataRow("a: &x <<\n*x : {b: 1}\nc: 1", "{\"a\": \"<<\", \"<<\": {\"b\": 1}, \"c\": 1}\n")]
    public void ReadRecords_Documents_GivesTheirRecords(string yaml, string expected) => Assert.AreEqual(expected, Read(yaml));

    [TestMethod]
    [DataRow("a: &a {k: 1, l: {m: 1, n: 2}}\nb: {<<: *a, l: 5}", "{\"a\": {\"k\": 1, \"l\": {\"m\": 1, \"n\": 2}}, \"b\": {\"k\": 1, \"l\": 5}}\n")]
    [DataRow("a: &a {k: 1}\n<<: *a\nc: {l: 5, <<: [{q: 1, k: 9}, *a]}", "{\"a\": {\"k\": 1}, \"k\": 1, \"c\": {\"l\": 5, \"q\": 1, \"k\": 9}}\n")]
    [DataRow("z: {<<: {<<: {y: 1, k: 1}, k: 2}, a: 1}", "{\"z\": {\"y\": 1, \"k\": 2, \"a\": 1}}\n")]
    [DataRow("!!merge \"<<\": {z: 1}\na: !!merge {b: 1}\n? !!merge 5\n: 6", "{\"z\": 1, \"a\": {\"b\": 1}, \"5\": 6}\n")]
    [DataRow("a: &m {x: 1}\n---\nc: *m\n<<: *m", "{\"a\": {\"x\": 1}}\n{\"c\": {\"x\": 1}, \"x\": 1}\n", DisplayName = "an anchor of an earlier document")]
    [DataRow("a: {k: 1, <<: {k: {b: 1, b: 2}}}", "{\"a\": {\"k\": 1}}\n", DisplayName = "the value of a hidden key is not decoded")]
    [DataRow("1: 1\n<<: {0x1F: 1, ~: 2, 1.0e3: 4}", "{\"1\": 1, \"31\": 1, \"<nil>\": 2, \"1000\": 4}\n")]
    [DataRow("x: 1\n<<: {0x1F: 1, 31: 4, ~: 2, true: 3, \"\": 7, b: 9}", "{\"x\": 1, \"31\": 4, \"true\": 3, \"\": 7, \"b\": 9, \"0x1F\": 1}\n", DisplayName = "keys merged among text keys stay as written")]
    [DataRow("w: {<<: {1: {b: 1, a: 1}, 0x1: 3}}\nv: {<<: {1: [{b: 1, a: 1}], 0x1: [1, 2]}}", "{\"w\": {\"1\": {\"a\": 1, \"b\": 1}, \"0x1\": 3}, \"v\": {\"1\": [{\"a\": 1, \"b\": 1}], \"0x1\": [1, 2]}}\n", DisplayName = "keys without a node of their own are sorted")]
    public void ReadRecords_MergeKeys_MergeAsMillerDoes(string yaml, string expected) => Assert.AreEqual(expected, Read(yaml));

    [TestMethod]
    [DataRow("---\n", "null")]
    [DataRow("- []", "array")]
    [DataRow("3", "int")]
    [DataRow("1.5", "float")]
    [DataRow("true", "bool")]
    [DataRow("\"\"", "empty")]
    [DataRow("2020-01-01", "string")]
    public void ReadRecords_NotAMap_ThrowsWithTheType(string yaml, string type) =>
        Assert.AreEqual("mlr: valid but unmillerable YAML: expected map (object); got " + type, Read(yaml));

    [TestMethod]
    [DataRow("a: *b", "unknown anchor 'b' referenced")]
    [DataRow("a: 1\na: 2", "unmarshal errors:\n  line 2: mapping key \"a\" already defined at line 1")]
    [DataRow("x: 1\n<<: 3", "map merge requires map or sequence of maps as the value")]
    [DataRow("<<: [{a: 1}, 3]", "map merge requires map or sequence of maps as the value")]
    [DataRow("a: &m [{x: 1}]\nb: {<<: *m}", "map merge requires map or sequence of maps as the value")]
    [DataRow("a: &a [*a]", "anchor 'a' value contains itself")]
    [DataRow("<<: &a {<<: *a}", "anchor 'a' value contains itself")]
    [DataRow("? [1]\n: 2", "invalid map key: []interface {}{1}")]
    [DataRow("1: 1\n<<: {? [1]: 2}", "runtime error: hash of unhashable type []interface {}")]
    [DataRow("? !!str {a: 1}\n: 2\n<<: {a: 1}", "runtime error: hash of unhashable type map[string]interface {}")]
    [DataRow("x: 1\n<<: {? [1]: 2, ? {a: 1}: 3}", "unmarshal errors:\n  line 2: cannot unmarshal !!seq into string\n  line 2: cannot unmarshal !!map into string")]
    [DataRow("a: [{b: 1, b: 2}, 3]", "unmarshal errors:\n  line 1: mapping key \"b\" already defined at line 1")]
    public void ReadRecords_TextTheLibraryRefuses_ThrowsItsMessage(string yaml, string message) =>
        Assert.AreEqual("mlr: yaml: " + message, Read(yaml));

    [TestMethod]
    [DataRow(500, "")]
    [DataRow(2, "{\"a\": 1}\n{\"b\": 2}\n")]
    [DataRow(1, "{\"a\": 1}\n{\"b\": 2}\n{\"c\": 3}\n")]
    public void ReadRecords_ErrorAfterRecords_LosesTheBatchInHand(int recordsPerBatch, string records) => Assert.AreEqual(
        records + "mlr: valid but unmillerable YAML: expected map (object); got int",
        Read("a: 1\n---\n- b: 2\n- c: 3\n- 4\n", recordsPerBatch));

    [TestMethod]
    public void ReadRecords_StreamReader_ReadsTheBytesBehindIt()
    {
        using StreamReader wide = new(new MemoryStream([.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes("a: é")]), new UTF8Encoding(false), false);
        using StreamReader latin = new(new MemoryStream(Encoding.Latin1.GetBytes("a: é")), Encoding.Latin1);
        using StreamReader broken = new(new MemoryStream([(byte)'a', (byte)':', (byte)' ', 0xFF]));

        Assert.AreEqual("{\"a\": \"é\"}\n", Read(wide), "the library decodes UTF-16");
        Assert.AreEqual("{\"a\": \"é\"}\n", Read(latin), "another encoding is the caller's");
        Assert.StartsWith("mlr: yaml: ", Read(broken));
    }

    [TestMethod]
    public void ReadRecords_NullInput_Throws() =>
        Assert.ThrowsExactly<ArgumentNullException>(() => new YamlRecordReader(500).ReadRecords(null!, TextWriter.Null));

    [TestMethod]
    public void Create_Yaml_MakesTheReader() =>
        Assert.IsInstanceOfType<YamlRecordReader>(RecordReaderCatalogue.Create("yaml", new InputFormatSettings()));

    /// <summary>Whole, the values would be 387 million strings.</summary>
    [TestMethod]
    public void ReadRecords_NineLevelsOfNineAliases_StopsBeforeTheValuesAreBuilt()
    {
        long before = GC.GetAllocatedBytesForCurrentThread();

        string result = Read(NineLevels);

        Assert.AreEqual("mlr: yaml: document contains excessive aliasing", result);
        Assert.IsLessThan(500_000_000, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    /// <summary>The next three have no time limit: work that grew faster than the text would take minutes, and recursion would end the process.</summary>
    [TestMethod]
    [DataRow("? ", "[", "]", "\n: 1", "invalid map key: []interface {}{[]interface {}{")]
    [DataRow("a: ", "[", "]", "", "snip data reads at most 1000 levels of maps and lists")]
    [DataRow("a: ", "{k: ", "}", "", "snip data reads at most 1000 levels of maps and lists")]
    [DataRow("a: ", "{<<: ", "}", "", "map merge requires map or sequence of maps as the value")]
    public void ReadRecords_NestedAsDeeplyAsTheParserAllows_DoesNotUseTheCallStack(string start, string open, string close, string end, string message) =>
        Assert.StartsWith("mlr: yaml: " + message, Read(start + Repeat(open, 9_990) + "1" + Repeat(close, 9_990) + end));

    [TestMethod]
    public void ReadRecords_ThousandLevels_GivesTheRecord()
    {
        string lists = Repeat("[", 999) + Repeat("]", 999);

        Assert.AreEqual($"{{\"a\": {lists}}}\n", Read("a: " + lists));
        Assert.AreEqual("mlr: yaml: snip data reads at most 1000 levels of maps and lists", Read($"a: [{lists}]"), "Snip's own limit");
    }

    [TestMethod]
    public void ReadRecords_KeyRepeatedVeryOften_LimitsTheReport()
    {
        string result = Read($"{{{Repeat("a: 1", 200_000, ",")}}}");

        Assert.StartsWith("mlr: yaml: unmarshal errors:\n  line 1: mapping key \"a\" already defined at line 1\n", result);
        Assert.IsLessThan(YamlUnmarshalErrors.MaximumLength + 1000, result.Length);
    }

    [TestMethod]
    public void ReadRecords_LongTextAliasedVeryOften_StopsAtSnipsOwnLimit()
    {
        string yaml = $"a: &a {new string('x', 1_000_000)}\nb: [{Repeat("*a", 1_100, ",")}]";

        Assert.AreEqual("mlr: yaml: document contains excessive aliasing", Read(yaml));
    }

    /// <summary>The value of <c>1</c> is decoded and that of <c>0x1</c> gives the order, so its merges are never decoded. mlr ends with a stack overflow here.</summary>
    [TestMethod]
    public void ReadRecords_MergesThatOnlyGiveAnOrder_StopAtSnipsOwnLimit()
    {
        string yaml = "a: {5: 5, <<: {1: {k: 1}, 0x1: &self {<<: *self}}}";

        Assert.AreEqual("mlr: yaml: document contains excessive aliasing", Read(yaml));
    }

    /// <summary>The value of <c>1</c> is decoded and that of <c>0x1</c> gives the order, so a key there that does not decode is named as written.</summary>
    [TestMethod]
    public void ReadRecords_OrderFromAMappingNeverDecoded_NamesItsKeysAsWritten()
    {
        string yaml = "a: {5: 5, <<: {1: {k: 1, x: 3}, 0x1: {!!int x: 2, ? [1] : 3, k: 4}}}";

        Assert.AreEqual("""{"a": {"5": 5, "1": {"x": 3, "k": 1}}}""", Read(yaml).TrimEnd());
    }
}
