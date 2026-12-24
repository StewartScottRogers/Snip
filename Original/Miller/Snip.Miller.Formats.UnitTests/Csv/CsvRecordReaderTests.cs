using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Formats.Json;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>Each expected output was measured with mlr 6.24.0: <c>mlr --icsv --ojsonl [flags] cat</c>, or <c>--csv</c> where the output is CSV.</summary>
[TestClass]
public sealed class CsvRecordReaderTests
{
    private const string Quoted = "a,b,c\n1,\"x,y\",3\n4,\"say \"\"hi\"\"\",\n\"7\",8 ,  9\n";

    [TestMethod]
    public void ReadRecords_QuotedFields_DequotesAndInfersTypes()
    {
        string records = ReadAsJsonLines(new CsvReaderOptions(), Quoted);

        Assert.AreEqual("{\"a\": 1, \"b\": \"x,y\", \"c\": 3}\n{\"a\": 4, \"b\": \"say \\\"hi\\\"\", \"c\": \"\"}\n{\"a\": 7, \"b\": \"8 \", \"c\": \"  9\"}\n", records);
    }

    [TestMethod]
    [DataRow("a,b\n1,2\n\n3,4\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", DisplayName = "an empty line")]
    [DataRow("a,b\n1,2\n,,\n\"\",\"\",\"\"\n3,4\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", DisplayName = "too many empty fields, quoted or not")]
    [DataRow("a,b,c\n,\n1,2,3\n\n\n", "{\"a\": 1, \"b\": 2, \"c\": 3}\n", DisplayName = "too few empty fields, and at the end")]
    [DataRow("\uFEFFa,b\r\n1,2\r\n\r\n3,4\r\n", "{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", DisplayName = "carriage returns")]
    [DataRow("a,b\n,\n", "{\"a\": \"\", \"b\": \"\"}\n", DisplayName = "a line as long as the header is a record")]
    [DataRow("a\n\n1\n", "{\"a\": \"\"}\n{\"a\": 1}\n", DisplayName = "an empty line is as long as a header of one field")]
    public void ReadRecords_SkipTrivialLines_PassesOverEmptyFieldsOfAnotherLength(string input, string expected) =>
        Assert.AreEqual(expected, ReadAsJsonLines(new CsvReaderOptions { SkipTrivialLines = true }, input));

    [TestMethod]
    [DataRow("a,b\n\n1\n", "mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row 3", DisplayName = "a short line")]
    [DataRow("a,b\n,,\n,,3\n", "mlr: CSV header/data length mismatch 2 != 3 at filename (stdin) row 3", DisplayName = "one field with text")]
    [DataRow("a,b\n , , \n", "mlr: CSV header/data length mismatch 2 != 3 at filename (stdin) row 2", DisplayName = "spaces")]
    [DataRow("a,b\n\"\",\"\",\" \"\n", "mlr: CSV header/data length mismatch 2 != 3 at filename (stdin) row 2", DisplayName = "a quoted space")]
    [DataRow("\na,b\n", "mlr: CSV header/data length mismatch 1 != 2 at filename (stdin) row 2", DisplayName = "an empty header line")]
    public void ReadRecords_SkipTrivialLines_FailsAtALineWithAnyTextAndCountsThePassedRows(string input, string expected)
    {
        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => ReadAsJsonLines(new CsvReaderOptions { SkipTrivialLines = true }, input));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    [DataRow(false, "{\"a\": 1, \"b\": 2}\n{\"a\": \"\"}\n{\"a\": \"\", \"b\": \"\", \"3\": \"\"}\n")]
    [DataRow(true, "{\"1\": \"a\", \"2\": \"b\"}\n{\"1\": 1, \"2\": 2}\n{\"1\": \"\"}\n{\"1\": \"\", \"2\": \"\", \"3\": \"\"}\n")]
    public void ReadRecords_SkipTrivialLinesWithRagged_ReadsThemAsRecords(bool implicitHeader, string expected) =>
        Assert.AreEqual(expected, ReadAsJsonLines(new CsvReaderOptions { SkipTrivialLines = true, AllowRaggedInput = true, ImplicitHeader = implicitHeader }, "a,b\n1,2\n\n,,\n"));

    [TestMethod]
    public void ReadRecords_ImplicitHeader_NamesFieldsByPosition()
    {
        string records = ReadAsJsonLines(new CsvReaderOptions { ImplicitHeader = true }, "a,b,c\n1,\"x,y\",3\n");

        Assert.AreEqual("{\"1\": \"a\", \"2\": \"b\", \"3\": \"c\"}\n{\"1\": 1, \"2\": \"x,y\", \"3\": 3}\n", records);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeader_CsvOutputWritesPositionalHeader()
    {
        (string records, _) = RoundTrip.Run(new CsvRecordReader(new RecordReaderOptions(), new CsvReaderOptions { ImplicitHeader = true }), new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), Quoted);

        Assert.AreEqual("1,2,3\na,b,c\n1,\"x,y\",3\n4,\"say \"\"hi\"\"\",\n7,8 ,  9\n", records);
    }

    [TestMethod]
    public void ReadRecords_Ragged_LeavesMissingFieldsOutAndNamesExtraOnesByPosition()
    {
        string records = ReadAsJsonLines(new CsvReaderOptions { AllowRaggedInput = true }, "a,b,c\n1,2\n3,4,5,6\n");

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4, \"c\": 5, \"4\": 6}\n", records);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeaderAndRagged_NamesEveryFieldByPosition()
    {
        string records = ReadAsJsonLines(new CsvReaderOptions { ImplicitHeader = true, AllowRaggedInput = true }, "a,b,c\n1,2\n3,4,5,6\n");

        Assert.AreEqual("{\"1\": \"a\", \"2\": \"b\", \"3\": \"c\"}\n{\"1\": 1, \"2\": 2}\n{\"1\": 3, \"2\": 4, \"3\": 5, \"4\": 6}\n", records);
    }

    [TestMethod]
    [DataRow("a,b\n1,2,3\n", "mlr: CSV header/data length mismatch 2 != 3 at filename rag.csv row 2")]
    [DataRow("a,b\n1,\"x\ny\"\n3\n", "mlr: CSV header/data length mismatch 2 != 1 at filename rag.csv row 3")]
    [DataRow("a,b\n1,2\n\nc,d,e\n", "mlr: CSV header/data length mismatch 2 != 1 at filename rag.csv row 3")]
    [DataRow("#hello\na,b\n1,2\n", "mlr: CSV header/data length mismatch 1 != 2 at filename rag.csv row 2")]
    [DataRow("a,b\n1,x\"y\"z\n", "mlr: CSV header/data length mismatch 2 != 1 at filename rag.csv row 2")]
    [DataRow("a,b\n1,\"x\"y\n", "mlr: CSV header/data length mismatch 2 != 1 at filename rag.csv row 2")]
    [DataRow("a,b\n1, \"x\"\n", "mlr: CSV header/data length mismatch 2 != 1 at filename rag.csv row 2")]
    public void ReadRecords_LengthMismatch_ThrowsMillersMessage(string input, string expected)
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null, "rag.csv").ToList());

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void ReadRecords_ImplicitHeaderLengthMismatch_CountsTheFirstLineAsRowOne()
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions { ImplicitHeader = true });
        using StringReader text = new("a,b\n1,2,3\n");

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null).ToList());

        Assert.AreEqual("mlr: CSV header/data length mismatch 2 != 3 at filename (stdin) row 2", error.Message);
    }

    [TestMethod]
    [DataRow("a\n\"x\"y\n", "mlr: parse error on line 2, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("a\nx\"y\n", "mlr: parse error on line 2, column 2: bare \" in non-quoted-field")]
    [DataRow("a\n\u00e9x\"y\n", "mlr: parse error on line 2, column 4: bare \" in non-quoted-field")]
    [DataRow("a,b\n\"x\nyy", "mlr: record on line 2; parse error on line 3, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("a,b\n\"unterm,2\n", "mlr: parse error on line 2, column 11: extraneous or missing \" in quoted-field")]
    public void ReadRecords_ParseErrorBeforeAnyField_ThrowsGosMessage(string input, string expected)
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null).ToList());

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void ReadRecords_LazyQuotes_KeepsStrayQuotes()
    {
        string records = ReadAsJsonLines(new CsvReaderOptions { LazyQuotes = true }, "a,b\n1,x\"y\"z\n2,\"ab\"cd\n3,\"p\nq\"\n");

        Assert.AreEqual("{\"a\": 1, \"b\": \"x\\\"y\\\"z\"}\n{\"a\": 2, \"b\": \"ab\\\"cd\\n3,\\\"p\\nq\"}\n", records);
    }

    [TestMethod]
    [DataRow("a,b\n\"x\"\"y\",2\n", "{\"a\": \"x\\\"y\", \"b\": 2}\n")]
    [DataRow("a,b\n1, \"x\"\n", "{\"a\": 1, \"b\": \" \\\"x\\\"\"}\n")]
    public void ReadRecords_LazyQuotes_ReadsQuotesAsGoDoes(string input, string expected)
    {
        Assert.AreEqual(expected, ReadAsJsonLines(new CsvReaderOptions { LazyQuotes = true }, input));
    }

    [TestMethod]
    public void ReadRecords_LazyQuotesUnterminatedField_TakesTheRestOfTheInput()
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions { LazyQuotes = true });
        using StringReader text = new("a,b\n\"unterm,2\n");

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null, "E.csv").ToList());

        Assert.AreEqual("mlr: CSV header/data length mismatch 2 != 1 at filename E.csv row 2", error.Message);
    }

    [TestMethod]
    [DataRow("a,b\r\n1,\"x\r\ny\"\r\n", "{\"a\": 1, \"b\": \"x\\ny\"}\n")]
    [DataRow("a,b\n1,2\r", "{\"a\": 1, \"b\": 2}\n")]
    [DataRow("\ufeffa,b\n1,2\n", "{\"a\": 1, \"b\": 2}\n")]
    [DataRow("a\n1\n\n2\n", "{\"a\": 1}\n{\"a\": \"\"}\n{\"a\": 2}\n")]
    [DataRow("a,,c,a\n1,2,3,4\n", "{\"a\": 1, \"\": 2, \"c\": 3, \"a_2\": 4}\n")]
    [DataRow("a,b\n1,\"x\"", "{\"a\": 1, \"b\": \"x\"}\n")]
    [DataRow("\"a b\",c\n1,2", "{\"a b\": 1, \"c\": 2}\n")]
    [DataRow("a,b\n", "")]
    [DataRow("", "")]
    public void ReadRecords_LineEndsByteOrderMarkAndHeaders_ReadsAsMillerDoes(string input, string expected)
    {
        Assert.AreEqual(expected, ReadAsJsonLines(new CsvReaderOptions(), input));
    }

    [TestMethod]
    public void ReadRecords_FieldSeparator_SplitsAtIt()
    {
        CsvRecordReader reader = new(new RecordReaderOptions { FieldSeparator = ";", RecordSeparator = "\r\n" }, new CsvReaderOptions());

        (string records, _) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), "a;b\n1;\"2;3\"\n");

        Assert.AreEqual("{\"a\": 1, \"b\": \"2;3\"}\n", records);
    }

    [TestMethod]
    public void ReadRecords_PassComments_SendsCommentLinesToCommentOutput()
    {
        CsvRecordReader reader = new(new RecordReaderOptions { Comments = CommentHandling.Pass, RecordSeparator = "\n" }, new CsvReaderOptions());

        (string records, string comments) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), "#hello\na,b\n1,2\n#x\n3,4\n#end");

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", records);
        Assert.AreEqual("#hello\n#x\n#end", comments);
    }

    [TestMethod]
    public void ReadRecords_SkipComments_DropsCommentLinesOnlyWhereARecordStarts()
    {
        CsvRecordReader reader = new(new RecordReaderOptions { Comments = CommentHandling.Skip }, new CsvReaderOptions());

        (string records, string comments) = RoundTrip.Run(reader, new CsvRecordWriter(new RecordWriterOptions(), new CsvWriterOptions()), "#c\na,b\n1,\"x\n#y\"\n");

        Assert.AreEqual("a,b\n1,\"x\n#y\"\n", records);
        Assert.AreEqual(string.Empty, comments);
    }

    [TestMethod]
    [DataRow("a,b,c\n1,  \"x,y\",3\n", "{\"a\": 1, \"b\": \"x,y\", \"c\": 3}\n", DisplayName = "quoted after spaces")]
    [DataRow("a, b,c\n 1,\t2,  3 \n", "{\"a\": 1, \"b\": 2, \"c\": \"3 \"}\n", DisplayName = "unquoted, tab, trailing space kept")]
    [DataRow("  \"a\", \"b\"\n  \"1\", \" x \"\n", "{\"a\": 1, \"b\": \" x \"}\n", DisplayName = "space inside quotes kept")]
    [DataRow("a,b\n1,  \"x\n  y\"\n", "{\"a\": 1, \"b\": \"x\\n  y\"}\n", DisplayName = "space inside a quoted field's next line kept")]
    [DataRow("a\n\u2003\u3000\u000b\u000c\u0085\u00a0z\n", "{\"a\": \"z\"}\n", DisplayName = "Unicode white space")]
    [DataRow("a\n\u200bz\n", "{\"a\": \"\u200bz\"}\n", DisplayName = "zero width space kept")]
    [DataRow("a\n\u001cz\n", "{\"a\": \"\\u001cz\"}\n", DisplayName = "file separator kept")]
    [DataRow("a,b\n1,   \n", "{\"a\": 1, \"b\": \"\"}\n", DisplayName = "only spaces")]
    [DataRow("a,b\n1,   ", "{\"a\": 1, \"b\": \"\"}\n", DisplayName = "only spaces at the end of the input")]
    [DataRow("a\n   \n\n2\n", "{\"a\": \"\"}\n{\"a\": \"\"}\n{\"a\": 2}\n", DisplayName = "blank lines")]
    [DataRow("a,b\r\n1,  \r\n", "{\"a\": 1, \"b\": \"\"}\n", DisplayName = "carriage return and line feed")]
    [DataRow("\ufeff  a,b\n1,2\n", "{\"a\": 1, \"b\": 2}\n", DisplayName = "byte order mark")]
    public void ReadRecords_TrimLeadingSpace_DropsWhiteSpaceBeforeEachField(string input, string expected)
    {
        Assert.AreEqual(expected, ReadAsJsonLines(new CsvReaderOptions { TrimLeadingSpace = true }, input));
    }

    [TestMethod]
    [DataRow("a,b\n1,  x\"y\n")]
    [DataRow("a,b\n1,  \"x\"y\"\n")]
    public void ReadRecords_TrimLeadingSpaceAndLazyQuotes_KeepsStrayQuotes(string input)
    {
        Assert.AreEqual("{\"a\": 1, \"b\": \"x\\\"y\"}\n", ReadAsJsonLines(new CsvReaderOptions { TrimLeadingSpace = true, LazyQuotes = true }, input));
    }

    [TestMethod]
    [DataRow("\t", "a\tb\n1\t\t2\n")]
    [DataRow(" ", "a b\n1  2\n")]
    public void ReadRecords_TrimLeadingSpaceWithWhiteSpaceSeparator_TrimsRepeatedSeparators(string separator, string input)
    {
        CsvRecordReader reader = new(new RecordReaderOptions { FieldSeparator = separator }, new CsvReaderOptions { TrimLeadingSpace = true });

        (string records, _) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), input);

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n", records);
    }

    [TestMethod]
    [DataRow("a\n  x\"y\n", "mlr: parse error on line 2, column 4: bare \" in non-quoted-field")]
    [DataRow("a\n  \"x\"y\n", "mlr: parse error on line 2, column 5: extraneous or missing \" in quoted-field")]
    [DataRow("a\n \u00a0\"x\"y\n", "mlr: parse error on line 2, column 6: extraneous or missing \" in quoted-field")]
    [DataRow("a\n \u00a0x\"y\n", "mlr: parse error on line 2, column 5: bare \" in non-quoted-field")]
    [DataRow("a\n  \"unterm\n", "mlr: parse error on line 2, column 11: extraneous or missing \" in quoted-field")]
    [DataRow("a,b\n  \"x\nyy", "mlr: record on line 2; parse error on line 3, column 3: extraneous or missing \" in quoted-field")]
    [DataRow("a,b\n1,  x\"y\n", "mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row 2")]
    [DataRow("a,b\n   \n", "mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row 2")]
    public void ReadRecords_TrimLeadingSpaceBadInput_CountsTheTrimmedBytesInTheColumn(string input, string expected)
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions { TrimLeadingSpace = true });
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null).ToList());

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    [DataRow(true, CommentHandling.Pass, "  #c\na,b\n1,2\n\t#t\r\n3,4\n  #end", "#c#t#end", DisplayName = "trimmed, passed without line feeds")]
    [DataRow(true, CommentHandling.Skip, "  #c\na,b\n1,2\n   #x,y  \n3,4\n", "", DisplayName = "trimmed, skipped with any number of fields")]
    [DataRow(false, CommentHandling.Pass, "\"#c\"\na,b\n1,2\n3,4\n", "#c", DisplayName = "quoted, passed without its quotes")]
    [DataRow(false, CommentHandling.Skip, "a,b\n1,2\n\"#x\",y\n3,4\n", "", DisplayName = "quoted, skipped")]
    public void ReadRecords_FirstFieldStartsWithCommentPrefixOnceParsed_IsAComment(bool trim, CommentHandling handling, string input, string expectedComments)
    {
        CsvRecordReader reader = new(new RecordReaderOptions { Comments = handling }, new CsvReaderOptions { TrimLeadingSpace = trim });

        (string records, string comments) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), input);

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n{\"a\": 3, \"b\": 4}\n", records);
        Assert.AreEqual(expectedComments, comments);
    }

    [TestMethod]
    [DataRow(CommentHandling.Pass, "a,b\n  \"#x\",2\n", "Internal coding error detected at file record_reader_csv.go line 420")]
    [DataRow(CommentHandling.Skip, "a,b\n  #x,2\n3\n", "mlr: CSV header/data length mismatch 2 != 1 at filename (stdin) row 2")]
    public void ReadRecords_CommentOnceParsedThenError_ThrowsMillersMessage(CommentHandling handling, string input, string expected)
    {
        CsvRecordReader reader = new(new RecordReaderOptions { Comments = handling }, new CsvReaderOptions { TrimLeadingSpace = true });
        using StringReader text = new(input);

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => reader.ReadRecords(text, TextWriter.Null).ToList());

        Assert.AreEqual(expected, error.Message);
    }

    /// <summary>Measured with <c>mlr --icsv --ojson --ifs '\xe9' cat</c>, which splits at U+00E9: the byte's value is the character's code point.</summary>
    [TestMethod]
    public void ReadRecords_SeparatorOneByteAbove7F_SplitsAtThatCodePoint()
    {
        CsvRecordReader reader = new(new RecordReaderOptions { FieldSeparator = SeparatorNames.Resolve(@"\xe9") }, new CsvReaderOptions());

        (string records, _) = RoundTrip.Run(reader, new JsonLinesRecordWriter(false), "a\u00e9b\n1\u00e92\n");

        Assert.AreEqual("{\"a\": 1, \"b\": 2}\n", records);
    }

    [TestMethod]
    [DataRow("::", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow("", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow("\u00e9", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow("\u241f", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow("\uff0c", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow(null, ";", "mlr: for CSV, IRS cannot be altered; LF vs CR/LF is autodetected")]
    public void Constructor_BadSeparator_ThrowsMillersMessage(string? fieldSeparator, string? recordSeparator, string expected)
    {
        RecordReaderOptions options = new() { FieldSeparator = fieldSeparator, RecordSeparator = recordSeparator };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => new CsvRecordReader(options, new CsvReaderOptions()));

        Assert.AreEqual(expected, error.Message);
    }

    /// <summary>Measured with <c>mlr --icsv --pass-comments-with // --ojson cat sl.csv</c> and <c>--skip-comments-with</c>; each exits 1.</summary>
    [TestMethod]
    [DataRow(CommentHandling.Pass, "//")]
    [DataRow(CommentHandling.Skip, "//")]
    [DataRow(CommentHandling.Pass, "")]
    [DataRow(CommentHandling.Skip, "\u00e9", DisplayName = "one character of two bytes")]
    public void Constructor_CommentPrefixNotOneByte_ThrowsMillersMessage(CommentHandling handling, string prefix)
    {
        RecordReaderOptions options = new() { Comments = handling, CommentPrefix = prefix };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => new CsvRecordReader(options, new CsvReaderOptions()));

        Assert.AreEqual("mlr: for CSV, the comment prefix must be a single character", error.Message);
    }

    [TestMethod]
    [DataRow(";;", null, "mlr: for CSV, IFS can only be a single character")]
    [DataRow(null, ";", "mlr: for CSV, IRS cannot be altered; LF vs CR/LF is autodetected")]
    public void Constructor_BadSeparatorAndCommentPrefix_ReportsTheSeparator(string? fieldSeparator, string? recordSeparator, string expected)
    {
        RecordReaderOptions options = new() { FieldSeparator = fieldSeparator, RecordSeparator = recordSeparator, Comments = CommentHandling.Pass, CommentPrefix = "//" };

        MillerFormatException error = Assert.ThrowsExactly<MillerFormatException>(() => new CsvRecordReader(options, new CsvReaderOptions()));

        Assert.AreEqual(expected, error.Message);
    }

    [TestMethod]
    public void Constructor_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvRecordReader(null!, new CsvReaderOptions()));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CsvRecordReader(new RecordReaderOptions(), null!));
    }

    [TestMethod]
    public void ReadRecords_NullArguments_Throw()
    {
        CsvRecordReader reader = new(new RecordReaderOptions(), new CsvReaderOptions());
        using StringReader text = new(string.Empty);

        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(null!, TextWriter.Null));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(text, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => reader.ReadRecords(text, TextWriter.Null, null!));
    }

    private static string ReadAsJsonLines(CsvReaderOptions csvOptions, string input)
    {
        (string records, _) = RoundTrip.Run(new CsvRecordReader(new RecordReaderOptions(), csvOptions), new JsonLinesRecordWriter(false), input);
        return records;
    }
}
