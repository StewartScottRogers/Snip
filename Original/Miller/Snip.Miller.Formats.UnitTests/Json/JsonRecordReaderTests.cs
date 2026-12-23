using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>Each expected message and output was measured with mlr 6.24.0: <c>mlr --ijson --ojsonl cat</c>.</summary>
[TestClass]
public sealed class JsonRecordReaderTests
{
    [TestMethod]
    public void ReadRecords_Fixture_GivesEachValueItsType()
    {
        List<MillerMap> records = Read(JsonFixture.Input);

        Assert.HasCount(3, records);
        MillerMap first = records[0];
        Assert.AreEqual(MillerValueKind.Int, first.Get("a").Kind);
        Assert.AreEqual(MillerValueKind.String, first.Get("c").Kind);
        Assert.AreEqual("1.50", first.Get("d").OutputText);
        Assert.AreSame(MillerValue.True, first.Get("f"));
        Assert.IsTrue(JsonNull.Is(first.Get("g")));
        Assert.AreEqual("q\"b\\s/\t\n\u00e9\u0001\ud83d\ude00", first.Get("s").OutputText);
        Assert.AreSame(MillerValue.Empty, first.Get("e"));
        Assert.AreEqual(MillerValueKind.Array, records[1].Get("z").Kind);
        Assert.AreEqual(0, records[2].Count);
    }

    /// <summary>Measured: <c>mlr --ijson --ojsonl put '$t = typeof($g); $u = typeof($s)'</c> gives <c>null</c> for the null and <c>string</c> for the text.</summary>
    [TestMethod]
    public void ReadRecords_NullAndTheStringNull_HaveDifferentKinds()
    {
        MillerMap record = Read("{\"g\":null,\"s\":\"null\",\"a\":[null]}")[0];

        Assert.AreSame(MillerValue.Null, record.Get("g"));
        Assert.AreEqual("null", record.Get("g").TypeName);
        Assert.AreSame(MillerValue.Null, record.Get("a").ArrayValue[0]);
        Assert.AreEqual("string", record.Get("s").TypeName);
        Assert.IsFalse(JsonNull.Is(record.Get("s")));
    }

    [TestMethod]
    [DataRow("{\"a\":1}{\"a\":2}\n[{\"a\":3},{\"a\":4}]", "{\"a\": 1}\n{\"a\": 2}\n{\"a\": 3}\n{\"a\": 4}\n")]
    [DataRow("{\"a\":1}\n{\"b\":\n2}", "{\"a\": 1}\n{\"b\": 2}\n")]
    [DataRow("{\"a\":1,\"a\":2}", "{\"a\": 2}\n")]
    [DataRow("{\"\":1}", "{\"\": 1}\n")]
    [DataRow("{ \"a\" : [ 1 , 2 ] , \"b\" : { } }\r\n", "{\"a\": [1, 2], \"b\": {}}\n")]
    [DataRow("{\"a\":\"\\ud800x\",\"b\":\"\\udc00\",\"c\":\"\\u00E9\\uD83D\\uDE00\",\"d\":\"\\b\\f\\r\"}", "{\"a\": \"\ufffdx\", \"b\": \"\ufffd\", \"c\": \"\u00e9\ud83d\ude00\", \"d\": \"\\b\\f\\r\"}\n")]
    [DataRow("{\"a\":0,\"b\":-1.5E+3,\"c\":2e-2,\"d\":false}", "{\"a\": 0, \"b\": -1.5E+3, \"c\": 2e-2, \"d\": false}\n")]
    [DataRow("", "")]
    [DataRow("   ", "")]
    public void ReadRecords_ValidInput_ReadsEveryObject(string input, string expected)
    {
        (string records, _) = RoundTrip.Run(new JsonRecordReader(new RecordReaderOptions(), new JsonListInput()), new JsonLinesRecordWriter(quoteAll: false), input);

        Assert.AreEqual(expected, records);
    }

    [TestMethod]
    [DataRow("3", "mlr: valid but unmillerable JSON. Expected map (JSON object); got int")]
    [DataRow("[1.5]", "mlr: valid but unmillerable JSON. Expected map (JSON object); got float")]
    [DataRow("\"x\"", "mlr: valid but unmillerable JSON. Expected map (JSON object); got string")]
    [DataRow("\"\"", "mlr: valid but unmillerable JSON. Expected map (JSON object); got empty")]
    [DataRow("true", "mlr: valid but unmillerable JSON. Expected map (JSON object); got bool")]
    [DataRow("null", "mlr: valid but unmillerable JSON. Expected map (JSON object); got null")]
    [DataRow("[[]]", "mlr: valid but unmillerable JSON. Expected map (JSON object); got array")]
    [DataRow("{\"a\":1} 2", "mlr: valid but unmillerable JSON. Expected map (JSON object); got int")]
    [DataRow("{\"a\":1", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\":12", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\"", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\":", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\":1,", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("[", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("[1,", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\":[1", "mlr: JSON parser: unexpected premature EOF")]
    [DataRow("{\"a\":\"x", "mlr: unexpected EOF")]
    [DataRow("{\"a", "mlr: unexpected EOF")]
    [DataRow("{\"a\":tr", "mlr: unexpected EOF")]
    [DataRow("{\"a\":-", "mlr: unexpected EOF")]
    [DataRow("{\"a\":1.", "mlr: unexpected EOF")]
    [DataRow("{\"a\":1e", "mlr: unexpected EOF")]
    [DataRow("{\"a\":\"\\u12", "mlr: unexpected EOF")]
    [DataRow("{\"a\":\"\\", "mlr: unexpected EOF")]
    [DataRow("{\"a\":1,}", "mlr: invalid character '}' looking for beginning of object key string")]
    [DataRow("{\"a\" 1}", "mlr: invalid character '1' after object key")]
    [DataRow("{a:1}", "mlr: invalid character 'a'")]
    [DataRow("{:2}", "mlr: invalid character ':'")]
    [DataRow("[{\"a\":1},]", "mlr: invalid character ']' looking for beginning of value")]
    [DataRow("{\"a\":tru}", "mlr: invalid character '}' in literal true (expecting 'e')")]
    [DataRow("{\"a\":nul}", "mlr: invalid character '}' in literal null (expecting 'l')")]
    [DataRow("{\"a\":f}", "mlr: invalid character '}' in literal false (expecting 'a')")]
    [DataRow("{\"a\":01}", "mlr: invalid character '1' after object key:value pair")]
    [DataRow("{\"a\":{\"b\":1 \"c\":2}}", "mlr: invalid character '\"' after object key:value pair")]
    [DataRow("{\"a\":-}", "mlr: invalid character '}' in numeric literal")]
    [DataRow("{\"a\":- 1}", "mlr: invalid character ' ' in numeric literal")]
    [DataRow("{\"a\":1.}", "mlr: invalid character '}' after decimal point in numeric literal")]
    [DataRow("{\"a\":1e}", "mlr: invalid character '}' in exponent of numeric literal")]
    [DataRow("{\"a\":1.5e+}", "mlr: invalid character '}' in exponent of numeric literal")]
    [DataRow("{\"a\":\"\\q\"}", "mlr: invalid character 'q' in string escape code")]
    [DataRow("{\"a\":\"\\u12\"}", "mlr: invalid character '\"' in \\u hexadecimal character escape")]
    [DataRow("{\"a\":1}x", "mlr: invalid character 'x' looking for beginning of value")]
    [DataRow("{\"a\":1}}", "mlr: invalid character '}' looking for beginning of value")]
    [DataRow("{\"a\":[1 2]}", "mlr: invalid character '2' after array element")]
    [DataRow("[{\"a\":1}{\"a\":2}]", "mlr: invalid character '{' after array element")]
    [DataRow("{\"a\":\"x\ty\"}", "mlr: invalid character '\\t' in string literal")]
    [DataRow("{\"a\":\"x\u0001y\"}", "mlr: invalid character '\\x01' in string literal")]
    [DataRow("{\"a\":0x1F}", "mlr: invalid character 'x' after object key:value pair")]
    [DataRow("\ufeff{\"a\":1}", "mlr: invalid character '\u00ef' looking for beginning of value")]
    [DataRow("# hi\n{\"a\":1}", "mlr: invalid character '#' looking for beginning of value")]
    public void ReadRecords_InvalidInput_ThrowsMillersMessage(string input, string expected)
    {
        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(() => Read(input));

        Assert.AreEqual(expected, exception.Message);
    }

    [TestMethod]
    public void ReadRecords_TopLevelArray_MarksTheListInput()
    {
        JsonListInput listInput = new();
        JsonRecordReader reader = new(new RecordReaderOptions(), listInput);
        using StringReader input = new("{\"a\":1} [{\"a\":2}]");

        List<MillerMap> records = [.. reader.ReadRecords(input, TextWriter.Null)];

        Assert.HasCount(2, records);
        Assert.IsTrue(listInput.WasSeen);
    }

    [TestMethod]
    public void ReadRecords_ObjectsOnly_LeavesTheListInputUnmarked()
    {
        JsonListInput listInput = new();
        JsonRecordReader reader = new(new RecordReaderOptions(), listInput);
        using StringReader input = new("{\"a\":1}");

        _ = reader.ReadRecords(input, TextWriter.Null).ToList();

        Assert.IsFalse(listInput.WasSeen);
    }

    /// <summary>Measured: <c>mlr --ijson --ojsonl --pass-comments cat</c> and <c>--skip-comments</c>; only a line that starts with the prefix is a comment.</summary>
    [TestMethod]
    [DataRow(CommentHandling.Pass, "#", "# hi\n{\"a\":1}\n# end", "{\"a\": 1}\n", "# hi\n# end\n")]
    [DataRow(CommentHandling.Skip, "#", "# hi\n{\"a\":1}\n# end", "{\"a\": 1}\n", "")]
    [DataRow(CommentHandling.Pass, "//", "// hi\r\n{\"a\":1}", "{\"a\": 1}\n", "// hi\n")]
    public void ReadRecords_Comments_TakesOutCommentLines(CommentHandling comments, string prefix, string input, string expectedRecords, string expectedComments)
    {
        RecordReaderOptions options = new() { Comments = comments, CommentPrefix = prefix };

        (string records, string passed) = RoundTrip.Run(new JsonRecordReader(options, new JsonListInput()), new JsonLinesRecordWriter(quoteAll: false), input);

        Assert.AreEqual(expectedRecords, records);
        Assert.AreEqual(expectedComments, passed);
    }

    /// <summary>Measured: <c>mlr --ijson --ojsonl --skip-comments cat</c> on a comment line and then an unfinished string.</summary>
    [TestMethod]
    public void ReadRecords_CommentsThenEndInsideAString_ThrowsUnexpectedEof()
    {
        RecordReaderOptions options = new() { Comments = CommentHandling.Skip };

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => RoundTrip.Run(new JsonRecordReader(options, new JsonListInput()), new JsonLinesRecordWriter(quoteAll: false), "# c\n{\"a\":\"x"));

        Assert.AreEqual("mlr: unexpected EOF", exception.Message);
    }

    [TestMethod]
    public void ReadRecords_InferType_DecidesNumbersAtEveryDepthAndNothingElse()
    {
        JsonRecordReader reader = new(new RecordReaderOptions { InferType = MillerValue.FromString }, new JsonListInput());
        using StringReader input = new("{\"a\":1.50,\"b\":[2,{\"c\":-3}],\"d\":true,\"e\":null}");

        MillerMap record = reader.ReadRecords(input, TextWriter.Null).Single();

        IReadOnlyList<MillerValue> nested = record.Get("b").ArrayValue;
        MillerValue[] values = [record.Get("a"), nested[0], nested[1].MapValue.Get("c"), record.Get("d"), record.Get("e")];
        Assert.AreEqual("string 1.50,string 2,string -3,bool true,null null", string.Join(',', values.Select(value => $"{value.TypeName} {value.OutputText}")));
    }

    [TestMethod]
    public void ReadRecords_CommentPrefixInsideALine_IsData()
    {
        RecordReaderOptions options = new() { Comments = CommentHandling.Skip };

        MillerFormatException exception = Assert.ThrowsExactly<MillerFormatException>(
            () => RoundTrip.Run(new JsonRecordReader(options, new JsonListInput()), new JsonLinesRecordWriter(quoteAll: false), "{\"a\":1, # x\n\"b\":2}\n"));

        Assert.AreEqual("mlr: invalid character '#' looking for beginning of object key string", exception.Message);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonRecordReader(null!, new JsonListInput()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new JsonRecordReader(new RecordReaderOptions(), null!));
    }

    [TestMethod]
    public void ReadRecords_NullArguments_Throw()
    {
        JsonRecordReader reader = new(new RecordReaderOptions(), new JsonListInput());
        using StringReader input = new(string.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(input, null!));
    }

    private static List<MillerMap> Read(string input)
    {
        using StringReader text = new(input);
        return [.. new JsonRecordReader(new RecordReaderOptions(), new JsonListInput()).ReadRecords(text, TextWriter.Null)];
    }
}
