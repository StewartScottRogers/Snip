namespace Snip.Csvkit.Csvjson.UnitTests;

/// <summary>
/// csvjson's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvjson.py</c> and <c>csvkit/cli.py</c>, agate
/// 1.14.2's <c>agate/table/from_csv.py</c>, <c>agate/table/__init__.py</c> and <c>agate/table/to_json.py</c>, and
/// CPython 3.14's <c>Lib/json/encoder.py</c>, since no csvkit binary runs in a lane.
/// </summary>
[TestClass]
public sealed class CsvjsonToolTests
{
    private const string Data = "[{\"a\": 1.0, \"b\": \"x\", \"c\": true}, {\"a\": 2.5, \"b\": null, \"c\": false}]";

    private const string Geo =
        "{\"type\": \"FeatureCollection\", \"bbox\": [-21.0, 10.5, -20.25, 11.0], \"features\": ["
        + "{\"type\": \"Feature\", \"properties\": {\"id\": \"1\", \"name\": \"Alpha\"}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [-20.25, 10.5]}}, "
        + "{\"type\": \"Feature\", \"properties\": {\"id\": \"2\", \"name\": \"Beta\"}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [-21.0, 11.0]}}]}";

    [TestMethod]
    [DataRow(new[] { "data.csv" }, Data, DisplayName = "Types are inferred: Number as float, Boolean, Text, empty as null (to_json.py lines 87-93)")]
    [DataRow(new[] { "-i", "2", "data.csv" }, "[\n  {\n    \"a\": 1.0,\n    \"b\": \"x\",\n    \"c\": true\n  },\n  {\n    \"a\": 2.5,\n    \"b\": null,\n    \"c\": false\n  }\n]", DisplayName = "-i indents with ',' and ': ' separators (encoder.py lines 155-157)")]
    [DataRow(new[] { "--indent", "0", "data.csv" }, "[\n{\n\"a\": 1.0,\n\"b\": \"x\",\n\"c\": true\n},\n{\n\"a\": 2.5,\n\"b\": null,\n\"c\": false\n}\n]", DisplayName = "--indent 0 puts newlines and no spaces")]
    [DataRow(new[] { "-i", "-1", "data.csv" }, "[\n{\n\"a\": 1.0,\n\"b\": \"x\",\n\"c\": true\n},\n{\n\"a\": 2.5,\n\"b\": null,\n\"c\": false\n}\n]", DisplayName = "A negative indent is ' ' * -1, no spaces")]
    [DataRow(new[] { "-k", "a", "data.csv" }, "{\"1\": {\"a\": 1.0, \"b\": \"x\", \"c\": true}, \"2.5\": {\"a\": 2.5, \"b\": null, \"c\": false}}", DisplayName = "-k keys by str(Decimal.normalize()) (to_json.py lines 63-79)")]
    [DataRow(new[] { "--key", "c", "data.csv" }, "{\"True\": {\"a\": 1.0, \"b\": \"x\", \"c\": true}, \"False\": {\"a\": 2.5, \"b\": null, \"c\": false}}", DisplayName = "--key keys by str() of a boolean")]
    [DataRow(new[] { "--stream", "data.csv" }, "{\"a\": 1.0, \"b\": \"x\", \"c\": true}\n{\"a\": 2.5, \"b\": null, \"c\": false}\n", DisplayName = "--stream writes one object per line (to_json.py lines 81-84)")]
    [DataRow(new[] { "-I", "data.csv" }, "[{\"a\": \"1\", \"b\": \"x\", \"c\": \"true\"}, {\"a\": \"2.5\", \"b\": null, \"c\": \"false\"}]", DisplayName = "-I leaves every column Text (cli.py lines 362-363)")]
    [DataRow(new[] { "--no-inference", "--blanks", "data.csv" }, "[{\"a\": \"1\", \"b\": \"x\", \"c\": \"true\"}, {\"a\": \"2.5\", \"b\": \"\", \"c\": \"false\"}]", DisplayName = "--blanks keeps an empty cell")]
    [DataRow(new[] { "data.csv", "--null-value", "x" }, "[{\"a\": 1.0, \"b\": null, \"c\": true}, {\"a\": 2.5, \"b\": null, \"c\": false}]", DisplayName = "--null-value adds a null value")]
    [DataRow(new[] { "-y", "0", "data.csv" }, Data, DisplayName = "-y 0 does not sniff")]
    [DataRow(new[] { "--snifflimit", "-1", "data.csv" }, Data, DisplayName = "--snifflimit -1 sniffs the whole file")]
    [DataRow(new[] { "-y", "-2", "data.csv" }, Data, DisplayName = "-y below -1 sniffs nothing")]
    [DataRow(new[] { "-K", "1", "skip.csv" }, "[{\"a\": true, \"b\": 2.0}]", DisplayName = "-K skips lines before the header")]
    [DataRow(new[] { "-H", "-I", "data.csv" }, "[{\"a\": \"a\", \"b\": \"b\", \"c\": \"c\"}, {\"a\": \"1\", \"b\": \"x\", \"c\": \"true\"}, {\"a\": \"2.5\", \"b\": null, \"c\": \"false\"}]", DisplayName = "-H names columns a, b, c and keeps the first row (from_csv.py lines 87-97)")]
    [DataRow(new[] { "-d", ";", "-y", "0", "semicolon.csv" }, "[{\"a\": true, \"b\": 2.0}]", DisplayName = "-d reads another delimiter")]
    [DataRow(new[] { "-e", "latin-1", "latin1.csv" }, "[{\"a\": \"\u00E9\", \"b\": true}]", DisplayName = "-e decodes the file; non-ASCII is written as it is (ensure_ascii=False)")]
    [DataRow(new[] { "--add-bom", "data.csv" }, "\uFEFF" + Data, DisplayName = "--add-bom")]
    [DataRow(new[] { "-l", "--zero", "-v", "-S", "data.csv" }, Data, DisplayName = "-l, --zero, -v and -S change nothing here")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "geo.csv" }, Geo, DisplayName = "--lat and --lon write a FeatureCollection with a bbox (csvjson.py lines 187-215)")]
    public void Run_Files_WritesCsvjsonsOutput(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--lat", "2", "--lon", "3", "geo.csv" }, Geo, DisplayName = "A column number counts from 0: match_column_identifier is given zero_based as its offset (lines 168-170)")]
    [DataRow(new[] { "--zero", "--lat", "3", "--lon", "4", "geo.csv" }, Geo, DisplayName = "With --zero a column number counts from 1")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--stream", "geo.csv" },
        "{\"type\": \"Feature\", \"properties\": {\"id\": \"1\", \"name\": \"Alpha\"}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [-20.25, 10.5]}}\n"
        + "{\"type\": \"Feature\", \"properties\": {\"id\": \"2\", \"name\": \"Beta\"}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [-21.0, 11.0]}}\n",
        DisplayName = "--stream with --lat and --lon writes one Feature per line (lines 136-138)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--no-bbox", "--crs", "EPSG:4326", "-y", "0", "geo0.csv" },
        "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"properties\": {\"id\": true}, \"geometry\": null}], \"crs\": {\"type\": \"name\", \"properties\": {\"name\": \"EPSG:4326\"}}}",
        DisplayName = "--no-bbox leaves the bbox out; --crs adds a named crs; a zero latitude gives no geometry, a lone 1 is a Boolean (lines 199-213, 251)")]
    [DataRow(new[] { "--lat", "lon", "--lon", "lat", "--no-bbox", "-y", "0", "geo0.csv" },
        "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"properties\": {\"id\": true}, \"geometry\": null}]}",
        DisplayName = "A zero longitude gives no geometry either (line 251)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--geometry", "geom", "-y", "0", "geom.csv" },
        "{\"type\": \"FeatureCollection\", \"bbox\": [3, 4, 3, 4], \"features\": [{\"type\": \"Feature\", \"properties\": {\"id\": true}, \"geometry\": {\"type\": \"Point\", \"coordinates\": [3, 4]}}]}",
        DisplayName = "--geometry reads the cell as JSON and leaves the geo columns out of the properties (lines 225, 240-241)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--type", "kind", "-k", "id", "-y", "0", "props.csv" },
        "{\"type\": \"FeatureCollection\", \"bbox\": [2.0, 1.0, 2.0, 1.0], \"features\": [{\"type\": \"Feature\", \"properties\": {}, \"id\": \"7\", \"geometry\": {\"type\": \"Point\", \"coordinates\": [2.0, 1.0]}}]}",
        DisplayName = "--type is left out, -k becomes the id, false cells are not properties, a true latitude reads as 1.0 (lines 223-232)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--no-bbox", "-y", "0", "text.csv" },
        "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"properties\": {}, \"geometry\": null}]}",
        DisplayName = "A latitude that is not a float gives no geometry (lines 244-249)")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "--lat", "lat", "--lon", "lon", "-k", "id", "geo.csv" },
        "{\"type\": \"Feature\", \"properties\": {\"name\": \"Alpha\"}, \"id\": \"1\", \"geometry\": {\"type\": \"Point\", \"coordinates\": [-20.25, 10.5]}}\n"
        + "{\"type\": \"Feature\", \"properties\": {\"name\": \"Beta\"}, \"id\": \"2\", \"geometry\": {\"type\": \"Point\", \"coordinates\": [-21.0, 11.0]}}\n",
        DisplayName = "--stream -I -y 0 streams GeoJSON features as text, -k allowed with --lat and --lon (lines 155-161)")]
    public void Run_Geo_WritesGeoJson(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new string[0], "a,b\n1,2\n", "[{\"a\": true, \"b\": 2.0}]", "", DisplayName = "No FILE reads standard input")]
    [DataRow(new[] { "-" }, "a\n1\n", "[{\"a\": true}]", CsvjsonRunner.SniffWarning, DisplayName = "One column cannot be sniffed: agate warns and reads it as excel")]
    [DataRow(new string[0], "", "[]", CsvjsonRunner.SniffWarning, DisplayName = "Empty input is an empty array")]
    [DataRow(new[] { "-K", "1" }, "# c\na,b\n1,2\n", "[{\"a\": true, \"b\": 2.0}]", CsvjsonRunner.SniffWarning, DisplayName = "-K on standard input: peek sees no bytes past readline's chunk (from_csv.py line 76)")]
    [DataRow(new[] { "-y", "0" }, "\n1,2\n", "[{\"a\": true, \"b\": 2.0}]",
        "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a', 'b')\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n",
        DisplayName = "An empty header row: letter names with agate's warning (table/__init__.py lines 81-91)")]
    [DataRow(new[] { "-y", "0" }, "\n1\n", "[{\"a\": true}]",
        "agate/table/from_csv.py:104: RuntimeWarning: Column names not specified. \"('a',)\" will be used as names.\n  return Table(rows, column_names, column_types, row_names=row_names)\n",
        DisplayName = "One letter name prints as a one-item tuple")]
    [DataRow(new[] { "-y", "0" }, "a,a,\n1,2,3\n", "[{\"a\": true, \"a_2\": 2.0, \"c\": 3.0}]",
        "agate/utils.py:288: DuplicateColumnWarning: Column name \"a\" already exists in Table. Column will be renamed to \"a_2\".\n  warn_duplicate_column(new_value, final_value)\n"
        + "agate/utils.py:272: UnnamedColumnWarning: Column 2 has no name. Using \"c\".\n  warn_unnamed_column(i, new_value)\n",
        DisplayName = "Repeated and empty names are made unique with warnings (utils.py lines 253-292)")]
    [DataRow(new[] { "-y", "0" }, "a,b\n\n1\n", "[{\"a\": null, \"b\": null}, {\"a\": true, \"b\": null}]", "", DisplayName = "A blank line is a row of nulls; a short row is padded (table/__init__.py lines 130-131)")]
    [DataRow(new[] { "-y", "0" }, "d,t,s\n2026-01-02,2026-01-02T03:04:05,5 minutes\n", "[{\"d\": \"2026-01-02\", \"t\": \"2026-01-02T03:04:05\", \"s\": \"0:05:00\"}]", "", DisplayName = "Date, DateTime and TimeDelta jsonify to strings")]
    [DataRow(new[] { "-y", "0" }, "n\n\"1,000\"\n-0\n", "[{\"n\": 1000.0}, {\"n\": -0.0}]", "", DisplayName = "Numbers lose their grouping; -0 stays negative")]
    [DataRow(new[] { "-y", "0" }, "n\nnan\n-inf\n", "[{\"n\": NaN}, {\"n\": -Infinity}]", "", DisplayName = "NaN and infinities are written as Python's json writes them")]
    [DataRow(new[] { "-y", "0", "-k", "n" }, "n\n100\n0.50\n", "{\"1E+2\": {\"n\": 100.0}, \"0.5\": {\"n\": 0.5}}", "", DisplayName = "-k normalizes a number: 100 keys as 1E+2")]
    [DataRow(new[] { "-y", "0", "-k", "n" }, "n\n0.00\n", "{\"0\": {\"n\": 0.0}}", "", DisplayName = "-k normalizes zero to 0")]
    [DataRow(new[] { "-y", "0", "-k", "n" }, "n\n", "{}", "", DisplayName = "-k with no rows is an empty object")]
    [DataRow(new[] { "-y", "0", "-k", "d" }, "d,t\n2026-01-02,\n", "{\"2026-01-02\": {\"d\": \"2026-01-02\", \"t\": null}}", "", DisplayName = "-k keys by str() of a date")]
    [DataRow(new[] { "-y", "0", "-k", "t" }, "d,t\n1,\n", "{\"None\": {\"d\": true, \"t\": null}}", "", DisplayName = "-k keys a null as None")]
    [DataRow(new[] { "-y", "0", "-H" }, "", "[]", "", DisplayName = "-H on empty input")]
    [DataRow(new[] { "-t", "-y", "0" }, "a\tb\n1\t2\n", "[{\"a\": true, \"b\": 2.0}]", "", DisplayName = "-t reads tabs")]
    [DataRow(new[] { "--tabs" }, "a\tb\n1\t2\n", "[{\"a\": true, \"b\": 2.0}]", "", DisplayName = "--tabs over a sniffed tab")]
    [DataRow(new[] { "-q", "'", "-y", "0" }, "a\n'x,y'\n", "[{\"a\": \"x,y\"}]", "", DisplayName = "-q reads another quote character")]
    [DataRow(new[] { "-u", "3", "-y", "0" }, "a\n\"x\n", "[{\"a\": \"\\\"x\"}]", "", DisplayName = "-u 3 keeps quotes as text, escaped in the JSON")]
    [DataRow(new[] { "-u", "2", "-y", "0" }, "\"a\"\n1\n\"x\"\n", "[{\"a\": \"1.0\"}, {\"a\": \"x\"}]", "", DisplayName = "-u 2: a float cell in a Text column is str(float)")]
    [DataRow(new[] { "--quoting", "2", "-y", "0" }, "\"a\"\n1.5\n", "[{\"a\": 1.5}]", "", DisplayName = "--quoting 2: a float column is a Number (Decimal(repr(d)))")]
    [DataRow(new[] { "-u", "2", "-y", "0" }, "0,\"b\"\n1,2\n", "[{\"a\": 1.0, \"b\": 2.0}]",
        "agate/utils.py:272: UnnamedColumnWarning: Column 0 has no name. Using \"a\".\n  warn_unnamed_column(i, new_value)\n",
        DisplayName = "-u 2: a 0.0 header is unnamed")]
    [DataRow(new[] { "-b", "-p", "\\", "-y", "0" }, "a\n\"x\\\"y\"\n", "[{\"a\": \"x\\\"y\"}]", "", DisplayName = "-b and -p read an escaped quote")]
    [DataRow(new[] { "-S", "-y", "0" }, "a, b\n1, 2\n", "[{\"a\": true, \"b\": 2.0}]", "", DisplayName = "-S skips the space after a delimiter")]
    [DataRow(new[] { "-y", "0", "--date-format", "%d/%m/%Y" }, "d\n02/01/2026\n", "[{\"d\": \"2026-01-02\"}]", "", DisplayName = "--date-format")]
    [DataRow(new[] { "-y", "0", "--datetime-format", "%d/%m/%Y %H:%M" }, "t\n02/01/2026 03:04\n", "[{\"t\": \"2026-01-02T03:04:00\"}]", "", DisplayName = "--datetime-format")]
    [DataRow(new[] { "-y", "0", "--no-leading-zeroes" }, "n\n007\n", "[{\"n\": \"007\"}]", "", DisplayName = "--no-leading-zeroes keeps 007 as text")]
    [DataRow(new[] { "-y", "0", "-L", "en_US" }, "n\n\"1,5\"\n", "[{\"n\": 15.0}]", "", DisplayName = "-L en_US groups with commas")]
    [DataRow(new[] { "--stream", "-I", "-y", "0" }, "a,b\n1\n2,3,4\n,\n", "{\"a\": \"1\", \"b\": null}\n{\"a\": \"2\", \"b\": \"3\"}\n{\"a\": \"\", \"b\": \"\"}\n", "", DisplayName = "Streaming: text as read, a short row's missing cells null (lines 142-153)")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "-i", "1" }, "a\n1\n", "{\n \"a\": \"1\"\n}\n", "", DisplayName = "Streaming takes -i")]
    [DataRow(new[] { "--stream", "-I", "-y", "0" }, "a,a\n1,2\n", "{\"a\": \"2\"}\n", "", DisplayName = "Streaming: a repeated name keeps the last cell in the first place")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "-u", "2" }, "\"a\",1\n2,\"x\"\n", "{\"a\": 2.0, \"1.0\": \"x\"}\n", "", DisplayName = "Streaming -u 2: a float name is written as a float key")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "-H" }, "a\n1\n", "{\"a\": \"1\"}\n", "", DisplayName = "Streaming -H still takes the first row as names")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "-K", "1" }, "#\na\n1\n", "{\"a\": \"1\"}\n", "", DisplayName = "-K stops streaming: the table is read, then written one object per line")]
    public void Run_StandardInput_WritesCsvjsonsOutput(string[] arguments, string input, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(arguments, input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "missing.csv" }, "", "", "FileNotFoundError: [Errno 2] No such file or directory: 'missing.csv'\n", DisplayName = "Missing file")]
    [DataRow(new[] { "latin1.csv" }, "", "", "Your file is not \"utf-8-sig\" encoded. Please specify the correct encoding with the --encoding flag. Use the -v flag to see the complete error.\n", DisplayName = "Undecodable input")]
    [DataRow(new[] { "-y", "0" }, "a\n1,2\n", "", "ValueError: Row 0 has 2 values, but Table only has 1 columns.\n", DisplayName = "A row wider than the header (table/__init__.py lines 126-129)")]
    [DataRow(new[] { "-y", "0", "-k", "n" }, "n\n1\n1.0\n", "", "ValueError: Value 1 is not unique in the key column.\n", DisplayName = "-k with a repeated value (to_json.py lines 74-75)")]
    [DataRow(new[] { "-k", "zz", "data.csv" }, "", "", "KeyError: 'zz'\n", DisplayName = "-k naming no column (mapped_sequence.py line 88)")]
    [DataRow(new[] { "--stream", "-i", "2", "data.csv" }, "", "", "ValueError: newline and indent may not be specified together.\n", DisplayName = "--stream with -i while inferring (to_json.py lines 29-30)")]
    [DataRow(new[] { "--stream", "-I", "-y", "0" }, "", "", "StopIteration: \n", DisplayName = "Streaming empty input: next(rows) raises StopIteration (line 144)")]
    [DataRow(new[] { "-u", "2", "-y", "0" }, "1\n2\n", "", "ValueError: Column names must be strings or None.\n", DisplayName = "-u 2: a float header (utils.py lines 273-276)")]
    [DataRow(new[] { "--lat", "zz", "--lon", "lon", "geo.csv" }, "", "", "ColumnIdentifierError: Column 'zz' is invalid. It is neither an integer nor a column name. Column names are: 'id', 'name', 'lat', 'lon'\n", DisplayName = "--lat naming no column")]
    [DataRow(new[] { "--lat", "9", "--lon", "lon", "geo.csv" }, "", "", "ColumnIdentifierError: Column 9 is invalid. The last column is 'lon' at index 3.\n", DisplayName = "--lat past the last column, counted from 0")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "-y", "0", "geo0.csv" }, "", "", "TypeError: argument of type 'NoneType' is not a container or iterable\n", DisplayName = "A zero latitude breaks the bbox: 'coordinates' in None (line 268)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--no-bbox", "-y", "0", "delta.csv" }, "", "{\"type\": \"FeatureCollection\", \"features\": [{\"type\": \"Feature\", \"properties\": {\"s\": ", "TypeError: datetime.timedelta(seconds=300) is not JSON serializable\n", DisplayName = "A timedelta property: default_str_decimal refuses it after json.dump wrote what came before (cli.py line 469)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--no-bbox", "-y", "0", "null.csv" }, "", "", "TypeError: float() argument must be a string or a real number, not 'NoneType'\n", DisplayName = "An empty longitude: float(None) (line 245)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--geometry", "g", "-y", "0" }, "lat,lon,g\n1,2,{\n", "", "JSONDecodeError: Expecting property name enclosed in double quotes: line 1 column 2 (char 1)\n", DisplayName = "--geometry that is not JSON (line 241)")]
    [DataRow(new[] { "--lat", "lat", "--lon", "lon", "--geometry", "g", "-y", "0" }, "lat,lon,g\n1,2,\n", "", "TypeError: the JSON object must be str, bytes or bytearray, not NoneType\n", DisplayName = "--geometry on an empty cell: json.loads(None)")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "--lat", "lat", "--lon", "lon" }, "lat,lon\n1\n", "", "IndexError: list index out of range\n", DisplayName = "Streaming GeoJSON: a row without its longitude")]
    [DataRow(new[] { "--stream", "-I", "-y", "0", "--lat", "lat", "--lon", "lon" }, "lat,lon\n1,2,x\n", "", "IndexError: list index out of range\n", DisplayName = "Streaming GeoJSON: a row wider than the header")]
    [DataRow(new[] { "-i", "99999999999999999999", "data.csv" }, "", "", "OverflowError: cannot fit 'int' into an index-sized integer\n", DisplayName = "-i too large for ' ' * indent")]
    [DataRow(new[] { "-i", "4000000000", "data.csv" }, "", "", "MemoryError: \n", DisplayName = "-i larger than a string can be")]
    [DataRow(new[] { "-v", "-k", "zz", "data.csv" }, "", "", "KeyError: 'zz'\n", DisplayName = "-v writes the traceback's last line")]
    public void Run_Failure_WritesCsvkitsHandlerTextAndExitsOne(string[] arguments, string input, string expectedOutput, string expectedError)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(arguments, input);

        Assert.AreEqual(expectedError, error);
        Assert.AreEqual(expectedOutput, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FieldOverTheLimit_WritesAgatesFieldSizeLimitMessage()
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(["-z", "1", "-y", "0"], "ab\n");

        // The handler's type name is BL-259's; csvkit writes FieldSizeLimitError before this message.
        Assert.EndsWith(": CSV contains a field longer than the maximum length of 1 characters on line 1. Try raising the maximum with the field_size_limit parameter, or try setting quoting=csv.QUOTE_NONE.\n", error);
        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--lat", "lat", "data.csv" }, "--lon is required whenever --lat is specified.", DisplayName = "--lat without --lon (lines 61-62)")]
    [DataRow(new[] { "--lon", "lon", "data.csv" }, "--lat is required whenever --lon is specified.", DisplayName = "--lon without --lat (lines 63-64)")]
    [DataRow(new[] { "--crs", "x", "data.csv" }, "--crs is only allowed when --lat and --lon are also specified.", DisplayName = "--crs without --lat (lines 66-67)")]
    [DataRow(new[] { "--type", "x", "data.csv" }, "--type is only allowed when --lat and --lon are also specified.", DisplayName = "--type without --lat (lines 68-69)")]
    [DataRow(new[] { "--geometry", "x", "data.csv" }, "--geometry is only allowed when --lat and --lon are also specified.", DisplayName = "--geometry without --lat (lines 70-71)")]
    [DataRow(new[] { "-k", "a", "--stream", "data.csv" }, "--key is only allowed with --stream when --lat and --lon are also specified.", DisplayName = "--key with --stream (lines 73-74)")]
    public void Run_OptionsMain_Refuses_ArgparseErrorExitsTwo(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(arguments);

        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: csvjson ", error);
        Assert.EndsWith("\ncsvjson: error: " + message + "\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_ArgumentErrorAfterAddBom_HasWrittenTheByteOrderMark()
    {
        (int exitCode, string output, _) = CsvjsonRunner.Run(["--add-bom", "--crs", "x", "data.csv"]);

        Assert.AreEqual("\uFEFF", output);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndNoFile_ArgparseErrorExitsTwo()
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run([], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, output);
        Assert.StartsWith("usage: csvjson ", error);
        Assert.EndsWith("\ncsvjson: error: You must provide an input file or piped data.\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndNoFileWhenStreaming_WarnsThenReads()
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(["--stream", "-I", "-y", "0"], "a\n1\n", standardInputIsTerminal: true);

        Assert.AreEqual("No input file or piped data provided. Waiting for standard input:\n", error);
        Assert.AreEqual("{\"a\": \"1\"}\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_TerminalAndAFile_ReadsTheFile()
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run(["data.csv"], standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(Data, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("-V", DisplayName = "-V")]
    [DataRow("--version", DisplayName = "--version")]
    public void Run_Version_PrintsCsvjson220(string option)
    {
        (int exitCode, string output, string error) = CsvjsonRunner.Run([option]);

        Assert.AreEqual("csvjson 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_PrintsUsageWithCommonAndOwnOptions()
    {
        (int exitCode, string output, _) = CsvjsonRunner.Run(["-h"]);

        Assert.StartsWith("usage: csvjson [-h]", output);
        Assert.Contains("Convert a CSV file into JSON (or GeoJSON).", output);
        Assert.Contains("--blanks", output);
        Assert.Contains("--no-bbox", output);
        Assert.Contains("--snifflimit", output);
        Assert.Contains("--no-inference", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_BadIntegerOption_ArgparseErrorExitsTwo()
    {
        (int exitCode, _, string error) = CsvjsonRunner.Run(["-i", "x", "data.csv"]);

        Assert.EndsWith("csvjson: error: argument -i/--indent: invalid int value: 'x'\n", error);
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_ProcessOverload_ParsesArgumentsInTheProcessSurroundings()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvjsonTool.Run(["--version"], new StringReader(string.Empty), output, error);

        Assert.AreEqual("csvjson 2.2.0\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }
}
