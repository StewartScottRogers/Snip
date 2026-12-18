namespace Snip.Csvkit.In2csv.UnitTests;

/// <summary>
/// in2csv's formats and options end to end, pinned from csvkit 2.2.0's <c>csvkit/utilities/in2csv.py</c>,
/// <c>csvkit/convert/</c> and agate 1.14.2's <c>Table</c>, since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class In2csvToolTests
{
    private const string SniffWarning = "agate/table/from_csv.py:83: RuntimeWarning: Error sniffing CSV dialect: Could not determine delimiter\n  kwargs['dialect'] = csv.Sniffer().sniff(sample)\n";

    [TestMethod]
    [DataRow(new[] { "data.csv" }, "a,b,c,d\n1,True,2020-01-02,x\n2.50,False,2021-12-31,\n", DisplayName = "csv: types inferred, Boolean csvify str(), Date isoformat, null empty (in2csv.py line 159)")]
    [DataRow(new[] { "-s", "schema.csv", "names.fixed" }, "name,age\nAlice,30\nBob,4\n", DisplayName = "fixed: -s implies the format; one-based starts (fixed.py lines 166-184)")]
    [DataRow(new[] { "--schema", "zero.csv", "names.fixed" }, "name,age\nAlice,30\nBob,4\n", DisplayName = "fixed: zero-based starts")]
    [DataRow(new[] { "-f", "fixed", "-s", "schema.csv", "-K", "1", "names.fixed" }, "name,age\nBob,4\n", DisplayName = "fixed: -K skips input lines (fixed.py lines 32-37)")]
    [DataRow(new[] { "-l", "-s", "schema.csv", "names.fixed" }, "name,age\nAlice,30\nBob,4\n", DisplayName = "fixed: -l adds nothing, fixed2csv takes no writer arguments")]
    [DataRow(new[] { "data.json" }, "a,b/c,d/0,d/1,e\n1,True,1.5,x,\n2.0,,,,\n", DisplayName = "json: parse_object flattens with /, Decimal keeps 2.0 (from_object.py, utils.py lines 222-242)")]
    [DataRow(new[] { "-k", "rows", "keyed.js" }, "x\nhello\n", DisplayName = "json: -k takes the list under a top-level key; .js is json (from_json.py line 71)")]
    [DataRow(new[] { "--key", "rows", "-f", "json", "keyed.js" }, "x\nhello\n", DisplayName = "json: --key with -f json")]
    [DataRow(new[] { "-k", "rows", "data.json" }, "a,b/c,d/0,d/1,e\n1,True,1.5,x,\n2.0,,,,\n", DisplayName = "json: -k is ignored for a top-level list")]
    [DataRow(new[] { "-f", "ndjson", "data.ndjson" }, "a,b\n1,\n2,z\n", DisplayName = "ndjson: one document per line (from_json.py lines 44-49)")]
    [DataRow(new[] { "-f", "geojson", "places.geojson" }, "id,name,meta,tags,geojson,type,longitude,latitude\n1,A,\"{\"\"k\"\": 1}\",,\"{\"\"type\"\": \"\"Point\"\", \"\"coordinates\"\": [1.5, 2, 3]}\",Point,1.5,2\n,,,\"['x', 2]\",null,,,\n", DisplayName = "geojson: properties, geometry as json.dumps, a Point's coordinates (geojs.py)")]
    [DataRow(new[] { "-d", ";", "semicolon.csv" }, "a,b\n3,2\n", DisplayName = "csv: -d reads another delimiter")]
    [DataRow(new[] { "semicolon.csv" }, "a,b\n3,2\n", DisplayName = "csv: the sniffer finds ; in the first 1024 characters")]
    [DataRow(new[] { "-y", "-1", "semicolon.csv" }, "a,b\n3,2\n", DisplayName = "csv: -y -1 sniffs the whole file (in2csv.py line 122)")]
    [DataRow(new[] { "-K", "1", "comment.csv" }, "a,b\n3,2\n", DisplayName = "csv: -K skips lines before the header (from_csv.py lines 56-61)")]
    [DataRow(new[] { "--add-bom", "semicolon.csv" }, "\uFEFFa,b\n3,2\n", DisplayName = "--add-bom writes the byte-order mark first")]
    public void Run_Files_ConvertsAsIn2csvDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-f", "csv", "-H" }, "5,2\n3,4\n", "a,b\n5,2\n3,4\n", DisplayName = "-H: letter names, the warning filtered (cli.py lines 141-143)")]
    [DataRow(new[] { "-f", "csv", "-l" }, "a,b\n3,2\n", "line_number,a,b\n1,3,2\n", DisplayName = "-l: to_csv's writer numbers the rows")]
    [DataRow(new[] { "-f", "csv", "-I" }, "a,b\nNA,1\n", "a,b\n,1\n", DisplayName = "-I with sniffing: a Table of Text, nulls cast to None")]
    [DataRow(new[] { "-f", "csv", "-I", "-y", "0" }, "a,b\nNA,1\n", "a,b\nNA,1\n", DisplayName = "-I -y 0: a plain copy (in2csv.py lines 143-152)")]
    [DataRow(new[] { "-f", "csv", "-I", "-y", "0", "-l" }, "a,b\nNA,1\n", "line_number,a,b\n1,NA,1\n", DisplayName = "-I -y 0 -l: the copy's writer numbers the rows")]
    [DataRow(new[] { "-f", "csv", "-y", "0" }, "a,b\nt,1.0\n", "a,b\nTrue,1.0\n", DisplayName = "-y 0: no sniffing")]
    [DataRow(new[] { "-f", "csv", "-y", "0", "-u", "2" }, "\"a\",\"b\"\n1,\"x\"\n", "a,b\n1.0,x\n", DisplayName = "-u 2: unquoted floats are Numbers by their repr")]
    [DataRow(new[] { "-f", "csv", "--blanks", "-y", "0" }, "a\nNA\n", "a\nNA\n", DisplayName = "--blanks: no value is null")]
    [DataRow(new[] { "-f", "csv", "--null-value", "x", "-y", "0" }, "a\nx\n5\n", "a\n\"\"\n5\n", DisplayName = "--null-value adds a null value")]
    [DataRow(new[] { "-f", "csv", "-y", "0" }, "", "\n", DisplayName = "Empty input: no names, an empty header row")]
    [DataRow(new[] { "-f", "fixed", "-s", "zero.csv" }, "Alice 30\n", "name,age\nAlice,30\n", DisplayName = "fixed from standard input")]
    [DataRow(new[] { "-f", "json" }, "[{\"a\": \"x\"}]", "a\nx\n", DisplayName = "json from standard input")]
    [DataRow(new[] { "-f", "json" }, "\"a\U0001F600\"", "a\na\n\U0001F600\n", DisplayName = "json: a string's code points")]
    [DataRow(new[] { "-f", "csv", "--write-sheets", "" }, "a\nq\n", "a\nq\n", DisplayName = "An empty --write-sheets is not given")]
    [DataRow(new[] { "-f", "json" }, "[]", "\n", DisplayName = "json: an empty list writes an empty header row")]
    [DataRow(new[] { "-f", "json" }, "\"ab\"", "a\na\nb\n", DisplayName = "json: a string's characters are rows keyed by an empty name")]
    public void Run_StandardInput_ConvertsAsIn2csvDoes(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, input);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode, error);
    }

    [TestMethod]
    public void Run_SniffingFails_WarnsAsPythonDoes()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["single.csv"]);

        Assert.AreEqual(SniffWarning, error);
        Assert.AreEqual("a\n1\n2\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_BlankAndDuplicateNames_RenamesWithAgatesWarnings()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-y", "0", "blankheader.csv"]);

        Assert.AreEqual("a,b,a_2\n3,2,3\n", output);
        Assert.AreEqual(
            "agate/utils.py:272: UnnamedColumnWarning: Column 1 has no name. Using \"b\".\n  warn_unnamed_column(i, new_value)\n"
            + "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\n",
            error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_KeyNamesAnObject_RowsAreItsKeysUnderAnUnnamedColumn()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-f", "json", "-k", "k"], "{\"k\": {\"x\": 1}}");

        Assert.AreEqual("a\nx\n", output);
        Assert.AreEqual("agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_EmptyObjects_WarnsColumnNamesNotSpecified()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-f", "json"], "[{}, {}]");

        Assert.AreEqual("\n\n\n", output);
        Assert.AreEqual("agate/table/from_object.py:93: RuntimeWarning: Column names not specified. \"()\" will be used as names.\n  return Table(rows, column_names, row_names=row_names, column_types=column_types)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_EmptyHeaderLine_WarnsColumnNamesNotSpecifiedFromCsv()
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(["-f", "csv", "-y", "0"], "\n3,2\n");

        Assert.AreEqual("a,b\n3,2\n", output);
        Assert.AreEqual("agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a', 'b')\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n", error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-f", "csv" }, "", DisplayName = "No warning for a one-column header row, by contrast")]
    public void Run_EmptyInputWithSniffing_WarnsOnlyAboutTheSniff(string[] arguments, string input)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, input);

        Assert.AreEqual("\n", output);
        Assert.AreEqual(SniffWarning, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], In2csvArguments.StandardInputNeedsFormatError, DisplayName = "No format for standard input (in2csv.py line 99)")]
    [DataRow(new[] { "-" }, In2csvArguments.StandardInputNeedsFormatError, DisplayName = "No format for - (in2csv.py line 99)")]
    [DataRow(new[] { "data.txt" }, In2csvArguments.UnknownFormatError, DisplayName = "An extension that names no format (in2csv.py lines 102-103)")]
    [DataRow(new[] { "-n", "data.csv" }, In2csvArguments.NamesOnlyError, DisplayName = "-n with a csv (in2csv.py line 111)")]
    [DataRow(new[] { "--names", "-f", "json", "data.json" }, In2csvArguments.NamesOnlyError, DisplayName = "--names with json")]
    [DataRow(new[] { "-f", "bogus", "data.csv" }, "argument -f/--format: invalid choice: 'bogus' (choose from 'csv', 'dbf', 'fixed', 'geojson', 'json', 'ndjson', 'xls', 'xlsx')", DisplayName = "-f outside SUPPORTED_FORMATS (argparse)")]
    public void Run_ArgumentError_ExitsTwoWithUsage(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments);

        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: in2csv ", error);
        Assert.EndsWith("\nin2csv: error: " + message + "\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_AddBomThenArgumentError_WritesTheMarkFirst()
    {
        (int exitCode, string output, _) = In2csvRunner.Run(["--add-bom"]);

        Assert.AreEqual("\uFEFF", output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_ProcessSurroundings_PrintsTheVersion()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = In2csvTool.Run(["-V"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("in2csv 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-V", DisplayName = "-V")]
    [DataRow("--version", DisplayName = "--version")]
    public void Run_Version_PrintsIn2csvVersion(string option)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run([option]);

        Assert.AreEqual("in2csv 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "noextension" }, "", "ValueError: schema must not be null when format is \"fixed\"\n", DisplayName = "No extension guesses fixed, which needs a schema (in2csv.py lines 126-127)")]
    [DataRow(new[] { "-f", "fixed", "-s", "", "names.fixed" }, "", "ValueError: schema must not be null when format is \"fixed\"\n", DisplayName = "An empty -s is no schema")]
    [DataRow(new[] { "-f", "xlsx", "sheet.xlsx" }, "", "BadZipFile: File is not a zip file\n", DisplayName = "xlsx: a file that is not a zip (zipfile)")]
    [DataRow(new[] { "sheet.xlsx", "-n" }, "", "BadZipFile: File is not a zip file\n", DisplayName = "-n: a file that is not a zip")]
    [DataRow(new[] { "-f", "dbf", "x.dbf" }, "", "FileNotFoundError: [Errno 2] No such file or directory: 'x.dbf'\n", DisplayName = "dbf: a missing file")]
    [DataRow(new[] { "-f", "xls", "x.xls" }, "", "NotImplementedError: snip csv cannot read xls files yet\n", DisplayName = "xls is not ported yet (ADR-0127)")]
    [DataRow(new[] { "-n", "x.xls" }, "", "NotImplementedError: snip csv cannot read xls files yet\n", DisplayName = "-n with xls is not ported yet")]
    [DataRow(new[] { "missing.csv" }, "", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing file")]
    [DataRow(new[] { "-y", "0", "long.csv" }, "", "ValueError: Row 0 has 3 values, but Table only has 2 columns.\n", DisplayName = "A row longer than the header (table/__init__.py lines 126-129)")]
    [DataRow(new[] { "keyed.js" }, "", "TypeError: When converting a JSON document with a top-level dictionary element, a key must be specified.\n", DisplayName = "A top-level object without -k (from_json.py lines 65-69)")]
    [DataRow(new[] { "-k", "missing", "keyed.js" }, "", "KeyError: 'missing'\n", DisplayName = "-k names no key (from_json.py line 71)")]
    [DataRow(new[] { "-f", "ndjson", "-k", "x", "data.ndjson" }, "", "ValueError: key and newline may not be specified together.\n", DisplayName = "-k with ndjson (from_json.py lines 38-39)")]
    [DataRow(new[] { "-s", "missing.csv", "names.fixed" }, "", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "A missing schema is read before the input")]
    [DataRow(new[] { "-s", "schema.csv", "missing.fixed" }, "name,age\n", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.fixed'\n", DisplayName = "A missing fixed input after the header row is written")]
    [DataRow(new[] { "-s", "missing.csv", "-K", "1", "missing.fixed" }, "", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.fixed'\n", DisplayName = "With -K the input is read before the schema")]
    [DataRow(new[] { "--write-sheets", "-", "semicolon.csv" }, "a,b\n3,2\n", "BadZipFile: File is not a zip file\n", DisplayName = "--write-sheets - asks openpyxl for a csv's sheets (in2csv.py lines 183-184)")]
    [DataRow(new[] { "--write-sheets", "1", "semicolon.csv" }, "a,b\n3,2\n", "UnboundLocalError: cannot access local variable 'tables' where it is not associated with a value\n", DisplayName = "--write-sheets with a text format reaches an unassigned tables (in2csv.py line 200)")]
    [DataRow(new[] { "-z", "99999999999999999999", "semicolon.csv" }, "", "OverflowError: Python int too large to convert to C long\n", DisplayName = "-z past a C long")]
    public void Run_Exception_ExitsOneWithTheHandlersText(string[] arguments, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-f", "json" }, "[1,", "JSONDecodeError: Expecting value: line 1 column 4 (char 3)\n", DisplayName = "json: a truncated array")]
    [DataRow(new[] { "-f", "json", "-v" }, "[1,", "json.decoder.JSONDecodeError: Expecting value: line 1 column 4 (char 3)\n", DisplayName = "json: -v names the qualified type")]
    [DataRow(new[] { "-f", "ndjson" }, "{\"a\": 1}\n\n", "JSONDecodeError: Expecting value: line 2 column 1 (char 1)\n", DisplayName = "ndjson: a blank line is not a document")]
    [DataRow(new[] { "-f", "json" }, "5", "TypeError: 'int' object is not iterable\n", DisplayName = "json: a number is not a list of rows")]
    [DataRow(new[] { "-f", "geojson" }, "[]", "TypeError: JSON document is not valid GeoJSON: Root element is not an object.\n", DisplayName = "geojson: root not an object (geojs.py lines 18-19)")]
    [DataRow(new[] { "-f", "fixed", "-s", "-" }, "", "StopIteration: \n", DisplayName = "fixed: an empty schema has no header (fixed.py line 87)")]
    public void Run_BadInput_ExitsOneWithTheHandlersText(string[] arguments, string input, string expectedError)
    {
        (int exitCode, string output, string error) = In2csvRunner.Run(arguments, input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }
}
