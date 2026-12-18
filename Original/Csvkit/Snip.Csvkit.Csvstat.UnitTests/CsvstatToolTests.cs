namespace Snip.Csvkit.Csvstat.UnitTests;

/// <summary>
/// csvstat's options, pinned from csvkit 2.2.0's <c>csvkit/utilities/csvstat.py</c> and <c>csvkit/cli.py</c>, agate
/// 1.14.2's aggregations and CPython 3.14's <c>locale.format_string</c> in <c>en_US</c>, since no csvkit binary runs in a
/// lane. people.csv (<see cref="CsvstatRunner.People"/>) is <c>name,age,joined,score</c> over bob 30 2020-01-05 1.5,
/// Alice 25 2019-03-01 2.25, carol (no age) 2021-07-09 1000 and dave 25 (no date) -3: name infers as Text, age and
/// score as Number and joined as Date.
/// </summary>
[TestClass]
public sealed class CsvstatToolTests
{
    private const string NameBlock =
        "  1. \"name\"\n\n" +
        "\tType of data:          Text\n" +
        "\tContains null values:  False\n" +
        "\tNon-null values:       4\n" +
        "\tUnique values:         4\n" +
        "\tLongest value:         5 characters\n" +
        "\tMost common values:    bob (1x)\n" +
        "\t                       Alice (1x)\n" +
        "\t                       carol (1x)\n" +
        "\t                       dave (1x)\n\n";

    private const string AgeBlock =
        "  2. \"age\"\n\n" +
        "\tType of data:          Number\n" +
        "\tContains null values:  True (excluded from calculations)\n" +
        "\tNon-null values:       3\n" +
        "\tUnique values:         3\n" +
        "\tSmallest value:        25\n" +
        "\tLargest value:         30\n" +
        "\tSum:                   80\n" +
        "\tMean:                  26.667\n" +
        "\tMedian:                25\n" +
        "\tStDev:                 2.887\n" +
        "\tMost decimal places:   0\n" +
        "\tMost common values:    25 (2x)\n" +
        "\t                       30 (1x)\n" +
        "\t                       None (1x)\n\n";

    private const string JoinedBlock =
        "  3. \"joined\"\n\n" +
        "\tType of data:          Date\n" +
        "\tContains null values:  True (excluded from calculations)\n" +
        "\tNon-null values:       3\n" +
        "\tUnique values:         4\n" +
        "\tSmallest value:        2019-03-01\n" +
        "\tLargest value:         2021-07-09\n" +
        "\tMost common values:    2020-01-05 (1x)\n" +
        "\t                       2019-03-01 (1x)\n" +
        "\t                       2021-07-09 (1x)\n" +
        "\t                       None (1x)\n\n";

    private const string ScoreBlock =
        "  4. \"score\"\n\n" +
        "\tType of data:          Number\n" +
        "\tContains null values:  False\n" +
        "\tNon-null values:       4\n" +
        "\tUnique values:         4\n" +
        "\tSmallest value:        -3\n" +
        "\tLargest value:         1,000\n" +
        "\tSum:                   1,000.75\n" +
        "\tMean:                  250.188\n" +
        "\tMedian:                1.875\n" +
        "\tStDev:                 499.88\n" +
        "\tMost decimal places:   2\n" +
        "\tMost common values:    1.5 (1x)\n" +
        "\t                       2.25 (1x)\n" +
        "\t                       1,000 (1x)\n" +
        "\t                       -3 (1x)\n\n";

    private const string CsvHeader = "column_id,column_name,type,nulls,nonnulls,unique,min,max,sum,mean,median,stdev,len,maxprecision,freq\n";

    private const string AgeJson = "{\"column_id\": 2, \"column_name\": \"age\", \"type\": \"Number\", \"nulls\": true, \"nonnulls\": 3, \"unique\": 3, \"min\": 25.0, \"max\": 30.0, \"sum\": 80.0, \"mean\": 26.666666666666668, \"median\": 25.0, \"stdev\": 2.8867513459481287, \"maxprecision\": 0, \"freq\": [{\"value\": 25.0, \"count\": 2}, {\"value\": 30.0, \"count\": 1}, {\"value\": null, \"count\": 1}]}";

    [TestMethod]
    [DataRow(new[] { "people.csv" }, NameBlock + AgeBlock + JoinedBlock + ScoreBlock + "Row count: 4\n", DisplayName = "Every statistic not None, labels padded to 22, then the row count (print_stats, csvstat.py lines 274-329)")]
    [DataRow(new[] { "-c", "age,1", "people.csv" }, AgeBlock + NameBlock + "Row count: 4\n", DisplayName = "-c picks columns in its order")]
    [DataRow(new[] { "--columns", "2-3", "--zero", "people.csv" }, JoinedBlock + ScoreBlock + "Row count: 4\n", DisplayName = "--columns with a range and --zero")]
    [DataRow(new[] { "--csv", "people.csv" }, CsvHeader + "1,name,Text,False,4,4,,,,,,,5,,\"bob, Alice, carol, dave\"\n2,age,Number,True,3,3,25,30,80,26.667,25,2.887,,0,\"25, 30, None\"\n3,joined,Date,True,3,4,2019-03-01,2021-07-09,,,,,,,\"2020-01-05, 2019-03-01, 2021-07-09, None\"\n4,score,Number,False,4,4,-3,\"1,000\",\"1,000.75\",250.188,1.875,499.88,,2,\"1.5, 2.25, 1000, -3\"\n", DisplayName = "--csv: DictWriter rows, frequent values as str() joined by \", \" (print_csv, lines 331-343)")]
    [DataRow(new[] { "--json", "-c", "2", "people.csv" }, "[" + AgeJson + "]", DisplayName = "--json: decimals unformatted, as floats; no newline (print_json, lines 345-351; cli.py default_float_decimal)")]
    [DataRow(new[] { "--json", "-c", "3", "people.csv" }, "[{\"column_id\": 3, \"column_name\": \"joined\", \"type\": \"Date\", \"nulls\": true, \"nonnulls\": 3, \"unique\": 4, \"min\": \"2019-03-01\", \"max\": \"2021-07-09\", \"freq\": [{\"value\": \"2020-01-05\", \"count\": 1}, {\"value\": \"2019-03-01\", \"count\": 1}, {\"value\": \"2021-07-09\", \"count\": 1}, {\"value\": null, \"count\": 1}]}]", DisplayName = "--json writes dates in isoformat")]
    [DataRow(new[] { "--json", "-i", "2", "-c", "1", "--freq-count", "1", "people.csv" }, "[\n  {\n    \"column_id\": 1,\n    \"column_name\": \"name\",\n    \"type\": \"Text\",\n    \"nulls\": false,\n    \"nonnulls\": 4,\n    \"unique\": 4,\n    \"len\": 5.0,\n    \"freq\": [\n      {\n        \"value\": \"bob\",\n        \"count\": 1\n      }\n    ]\n  }\n]", DisplayName = "--json -i indents by spaces with , separators (json _make_iterencode)")]
    [DataRow(new[] { "--json", "--indent", "0", "-c", "1", "--freq-count", "-1", "people.csv" }, "[\n{\n\"column_id\": 1,\n\"column_name\": \"name\",\n\"type\": \"Text\",\n\"nulls\": false,\n\"nonnulls\": 4,\n\"unique\": 4,\n\"len\": 5.0,\n\"freq\": []\n}\n]", DisplayName = "--indent 0 breaks lines without spaces; an empty list is []")]
    [DataRow(new[] { "--type", "-c", "b", "semicolon.csv" }, "Text\n", DisplayName = "The default -y 1024 sniffs the ; delimiter")]
    [DataRow(new[] { "--unique", "--snifflimit", "-1", "-e", "latin-1", "latin1.csv" }, "  1. n: 2\n  2. v: 2\n", DisplayName = "--snifflimit -1 sniffs everything; -e decodes")]
    public void Run_File_ReportsAsCsvstatDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(arguments);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow("--type", "Number", "Number", DisplayName = "--type (get_type, line 371)")]
    [DataRow("--nulls", "True", "False", DisplayName = "--nulls: no \"excluded\" note in print_one")]
    [DataRow("--non-nulls", "3", "4", DisplayName = "--non-nulls (Count)")]
    [DataRow("--unique", "3", "4", DisplayName = "--unique counts None as a value (get_unique, line 375)")]
    [DataRow("--min", "25", "-3", DisplayName = "--min")]
    [DataRow("--max", "30", "1,000", DisplayName = "--max with the en_US grouping separator")]
    [DataRow("--sum", "80", "1,000.75", DisplayName = "--sum")]
    [DataRow("--mean", "26.667", "250.188", DisplayName = "--mean rounds through float with %.3f, then strips zeroes")]
    [DataRow("--median", "25", "1.875", DisplayName = "--median of an odd and an even count (percentiles.py)")]
    [DataRow("--stdev", "2.887", "499.88", DisplayName = "--stdev (sample)")]
    [DataRow("--len", "None", "None", DisplayName = "--len of a Number column is None (MaxLength.validate)")]
    [DataRow("--max-precision", "0", "2", DisplayName = "--max-precision")]
    [DataRow("--freq", "{ \"25\": 2, \"30\": 1, \"None\": 1 }", "{ \"1.5\": 1, \"2.25\": 1, \"1000\": 1, \"-3\": 1 }", DisplayName = "--freq prints str() of each value, unformatted")]
    public void Run_OneOperationOnTwoColumns_LabelsEachLine(string operation, string age, string score)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([operation, "-c", "age,score", "people.csv"]);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual($"  2. age: {age}\n  4. score: {score}\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--len", "-c", "name" }, "5\n", DisplayName = "One column: the bare value (csvstat.py lines 206-207)")]
    [DataRow(new[] { "--mean" }, "  1. name: None\n  2. age: 26.667\n  3. joined: None\n  4. score: 250.188\n", DisplayName = "No -c: every column; a statistic the column refuses is None")]
    [DataRow(new[] { "--freq", "-c", "2", "--freq-count", "2" }, "{ \"25\": 2, \"30\": 1 }\n", DisplayName = "--freq-count keeps the most common")]
    [DataRow(new[] { "--freq", "-c", "2", "--freq-count", "0" }, "{ \"25\": 2, \"30\": 1, \"None\": 1 }\n", DisplayName = "--freq-count 0 is falsy, so the default 5 (line 201)")]
    [DataRow(new[] { "--freq", "-c", "2", "--freq-count", "-1" }, "{  }\n", DisplayName = "A negative --freq-count keeps none (most_common)")]
    [DataRow(new[] { "--mean", "-c", "2", "--decimal-format", "%.1f" }, "26.7\n", DisplayName = "--decimal-format")]
    [DataRow(new[] { "--sum", "-c", "4", "-G" }, "1000.75\n", DisplayName = "-G drops the grouping separator")]
    [DataRow(new[] { "--sum", "-c", "4", "--no-grouping-separator", "--decimal-format", "%d" }, "1\n", DisplayName = "%d truncates to 1000, whose zeroes format_decimal strips")]
    [DataRow(new[] { "--sum", "-c", "4", "--decimal-format", "%d" }, "1,\n", DisplayName = "%d groups 1000 to 1,000, then format_decimal strips the zeroes (line 367)")]
    [DataRow(new[] { "--sum", "-c", "4", "--decimal-format", "%s %s" }, "None\n", DisplayName = "A format with two conversions raises IndexError: None (line 244)")]
    [DataRow(new[] { "--mean", "-c", "4", "--decimal-format", "~%e%%" }, "~2.501875e+02%\n", DisplayName = "%% and %e in --decimal-format")]
    [DataRow(new[] { "--count" }, "4\n", DisplayName = "--count: rows less the header (lines 174-182)")]
    [DataRow(new[] { "--count", "-H" }, "5\n", DisplayName = "--count -H counts the header row too")]
    [DataRow(new[] { "--names" }, "  1: name\n  2: age\n  3: joined\n  4: score\n", DisplayName = "--names (cli.py print_column_names)")]
    [DataRow(new[] { "-n", "--mean", "--median" }, "  1: name\n  2: age\n  3: joined\n  4: score\n", DisplayName = "-n comes before the operation checks")]
    [DataRow(new[] { "--add-bom", "--count" }, "\uFEFF4\n", DisplayName = "--add-bom")]
    public void Run_PeopleWithOptions_PrintsAsCsvstatDoes(string[] arguments, string expected)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([.. arguments, "people.csv"]);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--count", "-K", "1" }, "# note\nn,v\nb,2\na,1\n", "2\n", DisplayName = "--count after -K skipped lines")]
    [DataRow(new[] { "--count" }, "", "-1\n", DisplayName = "--count of an empty input is -1")]
    [DataRow(new[] { "--type", "-y", "0" }, "a;b\n2;x\n", "Text\n", DisplayName = "-y 0 does not sniff the ; delimiter: one Text column")]
    [DataRow(new[] { "--json", "-i", "-3" }, "", "[]", DisplayName = "An empty input has no columns: [] (a negative indent is no spaces)")]
    [DataRow(new[] { "--type", "-I", "-c", "1" }, "a\n1\n", "Text\n", DisplayName = "-I disables inference")]
    [DataRow(new[] { "--stdev" }, "a\n5\n", "None\n", DisplayName = "One value: the variance divides 0 by 0, so None")]
    [DataRow(new[] { "--mean", "-H" }, "1\n2\n", "1.5\n", DisplayName = "-H: no header row, letter names, no warning")]
    [DataRow(new[] { "--max" }, "t\n1:30\n45s\n1 day\n", "1 day, 0:00:00\n", DisplayName = "A TimeDelta maximum prints str(timedelta)")]
    [DataRow(new[] { "--mean" }, "t\n1:30\n45s\n1 day\n", "8:00:45\n", DisplayName = "A TimeDelta mean divides the microseconds")]
    [DataRow(new[] { "--min" }, "d\n2020-01-02 10:00:00\n2020-01-01 09:30:00\n", "2020-01-01 09:30:00\n", DisplayName = "A DateTime minimum prints str(datetime) with a space")]
    [DataRow(new[] { "--min" }, "b\ntrue\nfalse\n", "None\n", DisplayName = "Min refuses a Boolean column")]
    [DataRow(new[] { "--sum" }, "x\nnan\n1\n", "NaN\n", DisplayName = "A NaN sum is not finite, so printed as str()")]
    [DataRow(new[] { "--min" }, "x\nnan\n1\n", "None\n", DisplayName = "min() of a NaN and a number raises InvalidOperation: None")]
    [DataRow(new[] { "--sum" }, "x\n\n\n", "None\n", DisplayName = "A column of nulls infers as Boolean, which Sum refuses")]
    [DataRow(new[] { "--unique" }, "x\n1\n1.0\n1.00\n", "1\n", DisplayName = "Decimal('1') equals Decimal('1.0'): one unique value")]
    [DataRow(new[] { "--freq" }, "x\n1.0\n1\n2\n", "{ \"1.0\": 2, \"2\": 1 }\n", DisplayName = "A Counter key is the first of the equal values")]
    [DataRow(new[] { "--freq" }, "x\nnan\nnan\n", "{ \"NaN\": 1, \"NaN\": 1 }\n", DisplayName = "No NaN equals another")]
    [DataRow(new[] { "--sum", "-c", "b", "-d", "|" }, "a|b\n1|2\n", "2\n", DisplayName = "-d sets the delimiter (cli.py _extract_csv_reader_kwargs, lines 306-309)")]
    [DataRow(new[] { "--sum", "-c", "b", "-t", "-d", "|" }, "a\tb\n1\t2\n", "2\n", DisplayName = "-t is a tab and overrides -d")]
    [DataRow(new[] { "--unique", "-q", "'" }, "a\n'x,y'\n'x,y'\n", "1\n", DisplayName = "-q sets the quote character")]
    [DataRow(new[] { "--len", "-u", "3" }, "a\n\"x\"\n", "3\n", DisplayName = "-u 3 (QUOTE_NONE) keeps quotes as text")]
    [DataRow(new[] { "--len", "-b" }, "a\n\"x\"\"y\"\n", "4\n", DisplayName = "-b: a doubled quote ends the field and the rest is read as text (_csv.c QUOTE_IN_QUOTED_FIELD)")]
    [DataRow(new[] { "--len", "-p", "\\" }, "a\nx\\,y\n", "3\n", DisplayName = "-p escapes the delimiter")]
    [DataRow(new[] { "--len", "-c", "b", "-S" }, "a,b\n1, x\n", "1\n", DisplayName = "-S skips the space after the delimiter")]
    [DataRow(new[] { "--sum", "-L", "en_US" }, "a\n\"1,234.5\"\n", "1,234.5\n", DisplayName = "-L en_US parses grouped numbers")]
    [DataRow(new[] { "--nulls", "--blanks" }, "a\n1\nnull\n", "False\n", DisplayName = "--blanks keeps null as text")]
    [DataRow(new[] { "--nulls", "--null-value", "x" }, "a\n1\nx\n", "True\n", DisplayName = "--null-value adds a null")]
    [DataRow(new[] { "--min", "--date-format", "%d/%m/%Y" }, "d\n05/01/2020\n", "2020-01-05\n", DisplayName = "--date-format")]
    [DataRow(new[] { "--min", "--datetime-format", "%d/%m/%Y %H:%M" }, "d\n05/01/2020 10:30\n", "2020-01-05 10:30:00\n", DisplayName = "--datetime-format")]
    [DataRow(new[] { "--type", "--no-leading-zeroes" }, "a\n007\n", "Text\n", DisplayName = "--no-leading-zeroes: 007 is Text")]
    [DataRow(new[] { "--type" }, "a\n007\n", "Number\n", DisplayName = "Without --no-leading-zeroes, 007 is a Number")]
    [DataRow(new[] { "--count", "-v", "-l" }, "a\n1\n", "1\n", DisplayName = "-v and -l change nothing here: csvstat passes no writer kwargs (csvstat.py line 337)")]
    public void Run_StandardInput_PrintsAsCsvstatDoes(string[] arguments, string input, string expected)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([.. arguments, "-y", "0"], input);

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(expected, output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_JsonOfTimeDeltasAndDateTimes_WritesSecondsAndIsoformat()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--json", "--freq-count", "1", "-y", "0"], "t,d\n1:30,2020-01-02 10:00:00\n45s,2020-01-01 09:30:00\n");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("[{\"column_id\": 1, \"column_name\": \"t\", \"type\": \"TimeDelta\", \"nulls\": false, \"nonnulls\": 2, \"unique\": 2, \"min\": 45.0, \"max\": 90.0, \"sum\": 135.0, \"mean\": 67.5, \"freq\": [{\"value\": 90.0, \"count\": 1}]}, {\"column_id\": 2, \"column_name\": \"d\", \"type\": \"DateTime\", \"nulls\": false, \"nonnulls\": 2, \"unique\": 2, \"min\": \"2020-01-01T09:30:00\", \"max\": \"2020-01-02T10:00:00\", \"freq\": [{\"value\": \"2020-01-02T10:00:00\", \"count\": 1}]}]", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_JsonOfSpecialValues_WritesNaNInfinityBooleansAndEscapes()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--json", "-c", "1,2,3", "-y", "0"], "\"x\u0001\\\"\"\",b,n\ninf,true,nan\n-inf,false,\n");

        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, "[{\"column_id\": 1, \"column_name\": \"x\\u0001\\\\\\\"\", \"type\": \"Number\"");
        StringAssert.Contains(output, "\"min\": -Infinity, \"max\": Infinity");
        StringAssert.Contains(output, "\"freq\": [{\"value\": Infinity, \"count\": 1}, {\"value\": -Infinity, \"count\": 1}]");
        StringAssert.Contains(output, "\"freq\": [{\"value\": true, \"count\": 1}, {\"value\": false, \"count\": 1}]");
        StringAssert.Contains(output, "\"sum\": NaN");
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_CsvWithCarriageReturnInName_WritesItAsNewline()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--csv", "-y", "0"], "\"a\rb\"\nx\n");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(CsvHeader + "1,\"a\nb\",Text,False,1,1,,,,,,,1,,x\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_JsonOfControlCharactersInAName_EscapesThemByName()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--json", "-y", "0"], "\"t\tn\nr\rb\bf\f\\\"\"\"\nx\n");

        Assert.AreEqual(string.Empty, error);
        StringAssert.StartsWith(output, "[{\"column_id\": 1, \"column_name\": \"t\\tn\\nr\\rb\\bf\\f\\\\\\\"\", \"type\": \"Text\"");
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_JsonIndentPastAnIndex_RaisesOverflowError()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--json", "-i", "3000000000", "people.csv"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("OverflowError: cannot fit 'int' into an index-sized integer\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_UnknownLocale_ReportsUnknownLocaleError()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["-L", "en_XX", "people.csv"]);

        Assert.AreEqual(string.Empty, output);
        Assert.AreEqual("UnknownLocaleError: unknown locale 'en_XX'\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_GermanLocale_ParsesWithItsSymbolsAndPrintsInEnUs()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--sum", "-L", "de_DE", "-y", "0"], "a\n\"1.234,5\"\n");

        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual("1,234.5\n", output);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_BadDecimalFormatWithFrequentNumbers_RaisesAfterThePartialReport()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["-c", "2", "--decimal-format", "%s %s", "people.csv"]);

        Assert.AreEqual(
            "  2. \"age\"\n\n\tType of data:          Number\n\tContains null values:  True (excluded from calculations)\n\tNon-null values:       3\n\tUnique values:         3\n\tMost decimal places:   0\n\tMost common values:    ",
            output);
        Assert.AreEqual("IndexError: tuple index out of range\n", error);
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    public void Run_FieldLargerThanTheLimit_ReportsFieldSizeLimitError()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["-z", "1", "-y", "0"], "abc\n1\n");

        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "FieldSizeLimitError: ");
        Assert.AreEqual(1, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "--mean", "--median" }, "Only one operation argument may be specified (--mean, --median, etc).", DisplayName = "Two operations (csvstat.py lines 161-162)")]
    [DataRow(new[] { "--csv", "--min" }, "You may not specify --csv and an operation (--mean, --median, etc) at the same time.", DisplayName = "--csv and an operation (lines 164-166)")]
    [DataRow(new[] { "--json", "--freq" }, "You may not specify --json and an operation (--mean, --median, etc) at the same time.", DisplayName = "--json and an operation (lines 167-169)")]
    [DataRow(new[] { "--count", "--type" }, "You may not specify --count and an operation (--mean, --median, etc) at the same time.", DisplayName = "--count and an operation (lines 170-172)")]
    public void Run_ConflictingOptions_ErrorsWithExitCode2(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([.. arguments, "people.csv"]);

        Assert.AreEqual(string.Empty, output);
        StringAssert.StartsWith(error, "usage: csvstat [-h]");
        StringAssert.EndsWith(error, $"\ncsvstat: error: {message}\n");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    public void Run_StandardInputIsTerminalAndNoFile_ErrorsWithExitCode2()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([], standardInputIsTerminal: true);

        Assert.AreEqual(string.Empty, output);
        StringAssert.EndsWith(error, "\ncsvstat: error: You must provide an input file or piped data.\n");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-i", "x" }, "argument -i/--indent: invalid int value: 'x'", DisplayName = "-i takes an int")]
    [DataRow(new[] { "--freq-count", "1.5" }, "argument --freq-count: invalid int value: '1.5'", DisplayName = "--freq-count takes an int")]
    public void Run_BadIntegerOption_ErrorsWithExitCode2(string[] arguments, string message)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run([.. arguments, "people.csv"]);

        Assert.AreEqual(string.Empty, output);
        StringAssert.EndsWith(error, $"\ncsvstat: error: {message}\n");
        Assert.AreEqual(2, exitCode);
    }

    [TestMethod]
    [DataRow(new[] { "-V" }, DisplayName = "-V")]
    [DataRow(new[] { "--version" }, DisplayName = "--version")]
    public void Run_Version_PrintsCsvstat220(string[] arguments)
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(arguments);

        Assert.AreEqual("csvstat 2.2.0\n", output);
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_Help_DescribesCsvstatsOwnOptions()
    {
        (int exitCode, string output, string error) = CsvstatRunner.Run(["--help"]);

        StringAssert.StartsWith(output, "usage: csvstat [-h]");
        StringAssert.Contains(output, "Print descriptive statistics for each column in a CSV file.");
        StringAssert.Contains(output, "--decimal-format DECIMAL_FORMAT");
        StringAssert.Contains(output, "%-format specification for printing decimal numbers.");
        StringAssert.Contains(output, "-G, --no-grouping-separator");
        StringAssert.Contains(output, "--max-precision");
        Assert.AreEqual(string.Empty, error);
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void Run_ProcessSurroundings_ReadsTheGivenStandardInput()
    {
        using StringWriter output = new();
        using StringWriter error = new();

        int exitCode = CsvstatTool.Run(["--count", "-"], new StringReader("a\n1\n2\n"), output, error);

        Assert.AreEqual("2\n", output.ToString());
        Assert.AreEqual(0, exitCode);
    }

    [TestMethod]
    public void AsPythonException_OtherException_ReturnsItUnchanged()
    {
        InvalidOperationException error = new("x");

        Assert.AreSame(error, CsvstatTool.AsPythonException(error));
    }
}

