using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Arguments.UnitTests.Parsing;

/// <summary>
/// Pins CPython 3.14.11's argparse (Lib/argparse.py) for csvcut 2.2.0's parser. No csvkit
/// binary exists to measure (ADR-0066), so each expectation is read from that source:
/// usage from HelpFormatter._format_usage (lines 321-409), help from _format_action
/// (lines 527-580) and textwrap.wrap, errors from ArgumentParser.error (lines 2774-2785).
/// </summary>
[TestClass]
public sealed class ArgumentParserTests
{
    private static readonly string Usage80 =
        """
        usage: csvcut [-h] [-d DELIMITER] [-t] [-q QUOTECHAR] [-u {0,1,2,3}] [-b]
                      [-p ESCAPECHAR] [-z FIELD_SIZE_LIMIT] [-e ENCODING] [-S] [-H]
                      [-K SKIP_LINES] [-v] [-l] [--add-bom] [--zero] [-V] [-n]
                      [-c COLUMNS] [-C NOT_COLUMNS] [-x]
                      [FILE]

        """.ReplaceLineEndings("\n");

    private static readonly string Help80 =
        """
        usage: csvcut [-h] [-d DELIMITER] [-t] [-q QUOTECHAR] [-u {0,1,2,3}] [-b]
                      [-p ESCAPECHAR] [-z FIELD_SIZE_LIMIT] [-e ENCODING] [-S] [-H]
                      [-K SKIP_LINES] [-v] [-l] [--add-bom] [--zero] [-V] [-n]
                      [-c COLUMNS] [-C NOT_COLUMNS] [-x]
                      [FILE]

        Filter and truncate CSV files. Like the Unix "cut" command, but for tabular
        data.

        positional arguments:
          FILE                  The CSV file to operate on. If omitted, will accept
                                input as piped data via STDIN.

        options:
          -h, --help            show this help message and exit
          -d, --delimiter DELIMITER
                                Delimiting character of the input CSV file.
          -t, --tabs            Specify that the input CSV file is delimited with
                                tabs. Overrides "-d".
          -q, --quotechar QUOTECHAR
                                Character used to quote strings in the input CSV file.
          -u, --quoting {0,1,2,3}
                                Quoting style used in the input CSV file: 0 quote
                                minimal, 1 quote all, 2 quote non-numeric, 3 quote
                                none.
          -b, --no-doublequote  Whether or not double quotes are doubled in the input
                                CSV file.
          -p, --escapechar ESCAPECHAR
                                Character used to escape the delimiter if --quoting 3
                                ("quote none") is specified and to escape the
                                QUOTECHAR if --no-doublequote is specified.
          -z, --maxfieldsize FIELD_SIZE_LIMIT
                                Maximum length of a single field in the input CSV
                                file.
          -e, --encoding ENCODING
                                Specify the encoding of the input CSV file.
          -S, --skipinitialspace
                                Ignore whitespace immediately following the delimiter.
          -H, --no-header-row   Specify that the input CSV file has no header row.
                                Will create default headers (a,b,c,...).
          -K, --skip-lines SKIP_LINES
                                Specify the number of initial lines to skip before the
                                header row (e.g. comments, copyright notices, empty
                                rows).
          -v, --verbose         Print detailed tracebacks when errors occur.
          -l, --linenumbers     Insert a column of line numbers at the front of the
                                output. Useful when piping to grep or as a simple
                                primary key.
          --add-bom             Add the UTF-8 byte-order mark (BOM) to the output, for
                                Excel compatibility
          --zero                When interpreting or displaying column numbers, use
                                zero-based numbering instead of the default 1-based
                                numbering.
          -V, --version         Display version information and exit.
          -n, --names           Display column names and indices from the input CSV
                                and exit.
          -c, --columns COLUMNS
                                A comma-separated list of column indices, names or
                                ranges to be extracted, e.g. "1,id,3-5". Defaults to
                                all columns.
          -C, --not-columns NOT_COLUMNS
                                A comma-separated list of column indices, names or
                                ranges to be excluded, e.g. "1,id,3-5". Defaults to no
                                columns.
          -x, --delete-empty-rows
                                After cutting, delete rows which are completely empty.

        """.ReplaceLineEndings("\n");

    private static readonly string Help40 =
        """
        usage: csvcut [-h] [-d DELIMITER] [-t]
                      [-q QUOTECHAR]
                      [-u {0,1,2,3}] [-b]
                      [-p ESCAPECHAR]
                      [-z FIELD_SIZE_LIMIT]
                      [-e ENCODING] [-S] [-H]
                      [-K SKIP_LINES] [-v]
                      [-l] [--add-bom]
                      [--zero] [-V] [-n]
                      [-c COLUMNS]
                      [-C NOT_COLUMNS] [-x]
                      [FILE]

        Filter and truncate CSV files. Like
        the Unix "cut" command, but for
        tabular data.

        positional arguments:
          FILE            The CSV file to
                          operate on. If
                          omitted, will accept
                          input as piped data
                          via STDIN.

        options:
          -h, --help      show this help
                          message and exit
          -d, --delimiter DELIMITER
                          Delimiting character
                          of the input CSV
                          file.
          -t, --tabs      Specify that the
                          input CSV file is
                          delimited with tabs.
                          Overrides "-d".
          -q, --quotechar QUOTECHAR
                          Character used to
                          quote strings in the
                          input CSV file.
          -u, --quoting {0,1,2,3}
                          Quoting style used
                          in the input CSV
                          file: 0 quote
                          minimal, 1 quote
                          all, 2 quote non-
                          numeric, 3 quote
                          none.
          -b, --no-doublequote
                          Whether or not
                          double quotes are
                          doubled in the input
                          CSV file.
          -p, --escapechar ESCAPECHAR
                          Character used to
                          escape the delimiter
                          if --quoting 3
                          ("quote none") is
                          specified and to
                          escape the QUOTECHAR
                          if --no-doublequote
                          is specified.
          -z, --maxfieldsize FIELD_SIZE_LIMIT
                          Maximum length of a
                          single field in the
                          input CSV file.
          -e, --encoding ENCODING
                          Specify the encoding
                          of the input CSV
                          file.
          -S, --skipinitialspace
                          Ignore whitespace
                          immediately
                          following the
                          delimiter.
          -H, --no-header-row
                          Specify that the
                          input CSV file has
                          no header row. Will
                          create default
                          headers (a,b,c,...).
          -K, --skip-lines SKIP_LINES
                          Specify the number
                          of initial lines to
                          skip before the
                          header row (e.g.
                          comments, copyright
                          notices, empty
                          rows).
          -v, --verbose   Print detailed
                          tracebacks when
                          errors occur.
          -l, --linenumbers
                          Insert a column of
                          line numbers at the
                          front of the output.
                          Useful when piping
                          to grep or as a
                          simple primary key.
          --add-bom       Add the UTF-8 byte-
                          order mark (BOM) to
                          the output, for
                          Excel compatibility
          --zero          When interpreting or
                          displaying column
                          numbers, use zero-
                          based numbering
                          instead of the
                          default 1-based
                          numbering.
          -V, --version   Display version
                          information and
                          exit.
          -n, --names     Display column names
                          and indices from the
                          input CSV and exit.
          -c, --columns COLUMNS
                          A comma-separated
                          list of column
                          indices, names or
                          ranges to be
                          extracted, e.g.
                          "1,id,3-5". Defaults
                          to all columns.
          -C, --not-columns NOT_COLUMNS
                          A comma-separated
                          list of column
                          indices, names or
                          ranges to be
                          excluded, e.g.
                          "1,id,3-5". Defaults
                          to no columns.
          -x, --delete-empty-rows
                          After cutting,
                          delete rows which
                          are completely
                          empty.

        """.ReplaceLineEndings("\n");

    [TestMethod]
    [DataRow(new[] { "--bogus" }, "unrecognized arguments: --bogus", DisplayName = "unknown option")]
    [DataRow(new[] { "--n" }, "ambiguous option: --n could match --no-doublequote, --no-header-row, --names, --not-columns", DisplayName = "ambiguous prefix")]
    [DataRow(new[] { "-c" }, "argument -c/--columns: expected one argument", DisplayName = "missing argument")]
    [DataRow(new[] { "-z", "x" }, "argument -z/--maxfieldsize: invalid int value: 'x'", DisplayName = "invalid int")]
    [DataRow(new[] { "-u", "7" }, "argument -u/--quoting: invalid choice: '7' (choose from '0', '1', '2', '3')", DisplayName = "invalid choice")]
    public void Parse_CsvcutError_PrintsUsageAndErrorAndExitsTwo(string[] arguments, string message)
    {
        ArgumentParser parser = CsvcutParser.Create();

        ArgumentParseOutcome outcome = parser.Parse(arguments, CsvcutParser.Console());

        Assert.AreEqual(2, outcome.ExitCode);
        Assert.IsNull(outcome.Values);
        Assert.AreEqual(string.Empty, outcome.StandardOutput);
        Assert.AreEqual(Usage80 + "csvcut: error: " + message + "\n", outcome.StandardError);
    }

    [TestMethod]
    public void Parse_HelpWithColumnsUnset_PrintsHelpWrappedToEightyColumnsAndExitsZero()
    {
        ArgumentParser parser = CsvcutParser.Create();

        ArgumentParseOutcome outcome = parser.Parse(["-h"], CsvcutParser.Console());

        Assert.AreEqual(0, outcome.ExitCode);
        Assert.IsNull(outcome.Values);
        Assert.AreEqual(Help80, outcome.StandardOutput);
        Assert.AreEqual(string.Empty, outcome.StandardError);
    }

    [TestMethod]
    public void Parse_HelpWithColumnsForty_PrintsHelpWrappedToFortyColumns()
    {
        ArgumentParser parser = CsvcutParser.Create();

        ArgumentParseOutcome outcome = parser.Parse(["--help"], CsvcutParser.Console("40"));

        Assert.AreEqual(Help40, outcome.StandardOutput);
    }

    [TestMethod]
    public void Parse_VersionOption_PrintsProgAndVersionAndExitsZero()
    {
        ArgumentParser parser = CsvcutParser.Create();

        ArgumentParseOutcome outcome = parser.Parse(["-c", "1", "-V", "--bogus"], CsvcutParser.Console());

        Assert.AreEqual(0, outcome.ExitCode);
        Assert.AreEqual("csvcut 2.2.0\n", outcome.StandardOutput);
    }

    [TestMethod]
    public void Parse_CsvcutArguments_StoresEachDestination()
    {
        ArgumentParser parser = CsvcutParser.Create();

        ArgumentValues? values = parser.Parse(["data.csv", "--colu=1,3", "-tbu", "2", "-K", "-1"], CsvcutParser.Console()).Values;

        Assert.IsNotNull(values);
        Assert.AreEqual("data.csv", values["input_path"]);
        Assert.AreEqual("1,3", values["columns"]);
        Assert.AreEqual(true, values["tabs"]);
        Assert.AreEqual(false, values["doublequote"]);
        Assert.AreEqual(new System.Numerics.BigInteger(2), values["quoting"]);
        Assert.AreEqual(new System.Numerics.BigInteger(-1), values["skip_lines"]);
        Assert.AreEqual("utf-8-sig", values["encoding"]);
        Assert.IsNull(values["not_columns"]);
        Assert.AreEqual(false, values["zero_based"]);
        Assert.IsTrue(values.Contains("names_only"));
        Assert.IsFalse(values.Contains("help"));
    }

    [TestMethod]
    public void Error_ToolMessage_PrintsUsageAndMessageAndExitsTwo()
    {
        ArgumentParser parser = new("csvgrep");

        ArgumentParseOutcome outcome = parser.Error("You must specify at least one column to search using the -c option.", CsvcutParser.Console());

        Assert.AreEqual(2, outcome.ExitCode);
        Assert.AreEqual("usage: csvgrep [-h]\ncsvgrep: error: You must specify at least one column to search using the -c option.\n", outcome.StandardError);
    }

    [TestMethod]
    public void AddArgument_TakenOptionString_Throws()
    {
        ArgumentParser parser = new("tool");

        ArgumentException error = Assert.ThrowsExactly<ArgumentException>(() => parser.AddArgument(new Argument { OptionStrings = ["-x", "--help"] }));

        Assert.StartsWith("argument -x/--help: conflicting option string: --help", error.Message);
    }

    [TestMethod]
    public void AddArgument_PositionalWithoutDest_Throws()
    {
        ArgumentParser parser = new("tool");

        Assert.ThrowsExactly<ArgumentException>(() => parser.AddArgument(new Argument()));
    }

    [TestMethod]
    public void PublicMethods_NullArguments_Throw()
    {
        ArgumentParser parser = new("tool");

        Assert.ThrowsExactly<ArgumentNullException>(() => parser.AddArgument(null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => parser.Parse(null!, CsvcutParser.Console()));
        Assert.ThrowsExactly<ArgumentNullException>(() => parser.Parse([], null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => parser.Error("message", null!));
    }

    [TestMethod]
    [DataRow("-1", "A", DisplayName = "negative number")]
    [DataRow("-x y", "A", DisplayName = "contains a space")]
    [DataRow("-", "A", DisplayName = "a lone dash")]
    [DataRow("", "A", DisplayName = "empty")]
    [DataRow("-q", "O", DisplayName = "unknown short option")]
    public void Parse_DashedString_IsAnOperandOrAnUnknownOption(string argument, string kind)
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { Dest = "rest", Nargs = ArgumentNargs.ZeroOrMore });

        ArgumentParseOutcome outcome = parser.Parse([argument], CsvcutParser.Console());

        if (kind == "A")
        {
            Assert.AreEqual(argument, ((List<object?>)outcome.Values!["rest"]!)[0]);
        }
        else
        {
            Assert.EndsWith("tool: error: unrecognized arguments: -q\n", outcome.StandardError);
        }
    }

    [TestMethod]
    public void Parse_NegativeNumberOptionDefined_TreatsNegativeNumbersAsOptions()
    {
        ArgumentParser parser = new("tool");
        parser.AddArgument(new Argument { OptionStrings = ["-1"], Dest = "one", Action = ArgumentAction.StoreTrue });
        parser.AddArgument(new Argument { Dest = "rest", Nargs = ArgumentNargs.ZeroOrMore });

        ArgumentParseOutcome outcome = parser.Parse(["-2"], CsvcutParser.Console());

        Assert.EndsWith("tool: error: unrecognized arguments: -2\n", outcome.StandardError);
    }
}
