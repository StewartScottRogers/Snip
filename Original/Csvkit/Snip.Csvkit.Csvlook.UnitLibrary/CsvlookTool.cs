using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Table;
using Snip.Csvkit.Agate.Types.Inference;
using Snip.Csvkit.Arguments.Common;
using Snip.Csvkit.Arguments.Input;
using Snip.Csvkit.Arguments.Parsing;

namespace Snip.Csvkit.Csvlook;

/// <summary>
/// csvkit 2.2.0's csvlook (<c>csvkit/utilities/csvlook.py</c>, run through <c>CSVKitUtility.run</c>): reads the
/// input into an agate table with inferred column types (<c>Table.from_csv</c>) and prints it as a Markdown-compatible,
/// fixed-width table (<c>Table.print_table</c>), with <c>--max-rows</c>, <c>--max-columns</c>,
/// <c>--max-column-width</c> and <c>--max-precision</c> (default 3) limiting what is shown.
/// </summary>
public static class CsvlookTool
{
    /// <summary>A limit beyond any table's size, standing in for a larger Python integer.</summary>
    private static readonly BigInteger LimitBound = BigInteger.Pow(2, 40);

    /// <summary>Runs csvlook in the running process's surroundings.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError) =>
        Run(arguments, standardInput, standardOutput, standardError, CsvkitToolEnvironment.FromProcess());

    /// <summary>Runs csvlook on the system clock.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment) =>
        Run(arguments, standardInput, standardOutput, standardError, environment, TimeProvider.System);

    /// <summary>Runs csvlook.</summary>
    /// <param name="arguments">The arguments after the tool's name.</param>
    /// <param name="standardInput">Standard input.</param>
    /// <param name="standardOutput">Standard output.</param>
    /// <param name="standardError">Standard error.</param>
    /// <param name="environment">The tool's surroundings.</param>
    /// <param name="timeProvider">The clock date and date-time inference reads.</param>
    /// <returns>The exit code: 0, 1 when an exception ended the run, 2 for an argument error.</returns>
    public static int Run(IReadOnlyList<string> arguments, TextReader standardInput, TextWriter standardOutput, TextWriter standardError, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(standardInput);
        ArgumentNullException.ThrowIfNull(standardOutput);
        ArgumentNullException.ThrowIfNull(standardError);
        ArgumentNullException.ThrowIfNull(environment);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentParser parser = CsvlookArguments.CreateParser(environment.ReadEnvironmentVariable);
        ArgumentParseOutcome outcome = parser.Parse(arguments, environment.ParserConsole);
        if (outcome.Values is null)
        {
            return WriteOutcome(outcome, standardOutput, standardError);
        }

        CommonArguments values = new(outcome.Values);
        string encoding = (string)values.GetAttribute("encoding")!;
        try
        {
            return Look(parser, values, new CsvlookStreams(standardInput, standardOutput, standardError), environment, timeProvider);
        }
        catch (Exception error) when (error is PythonException or DecoderFallbackException or AgateFieldSizeLimitException or NotSupportedException)
        {
            return CsvkitExceptionHandler.Report(error, CommonArguments.IsTrue(values.GetAttribute("verbose")), encoding, standardError);
        }
    }

    private static int WriteOutcome(ArgumentParseOutcome outcome, TextWriter standardOutput, TextWriter standardError)
    {
        standardOutput.Write(outcome.StandardOutput);
        standardError.Write(outcome.StandardError);
        return outcome.ExitCode;
    }

    /// <summary><c>run</c> and <c>main</c> (cli.py lines 130-149, csvlook.py lines 37-65).</summary>
    private static int Look(ArgumentParser parser, CommonArguments values, CsvlookStreams streams, CsvkitToolEnvironment environment, TimeProvider timeProvider)
    {
        CsvReaderArguments readerArguments = values.ExtractCsvReaderArguments();
        CsvkitInputFile inputFile = CsvkitInputFile.Open(values.GetAttribute("input_path") as string, (string)values.GetAttribute("encoding")!, streams.Input, environment.OpenFile);
        if (CommonArguments.IsTrue(values.GetAttribute("add_bom")))
        {
            streams.Output.Write('\uFEFF');
        }

        if (values.AdditionalInputExpected(environment.StandardInputIsTerminal))
        {
            return WriteOutcome(parser.Error(CsvlookArguments.InputError, environment.ParserConsole), streams.Output, streams.Error);
        }

        string numberTruncation = CommonArguments.IsTrue(values.GetAttribute("no_number_ellipsis")) ? string.Empty : AgateTablePrinter.NumberTruncation;
        BigInteger sniffLimit = (BigInteger)values.GetAttribute("sniff_limit")!;
        AgateCsvTableOptions options = readerArguments.ToTableOptions() with
        {
            SkipLines = (BigInteger)values.GetAttribute("skip_lines")!,
            SniffLimit = sniffLimit == BigInteger.MinusOne ? null : sniffLimit,
            RowLimit = values.GetAttribute("max_rows") as BigInteger?,
            LineNumbers = CommonArguments.IsTrue(values.GetAttribute("line_numbers")),
        };
        AgateTypeTester tester = CsvkitColumnTypes.Get(TypeArguments(values), timeProvider);
        AgateWarnings warnings = new(streams.Error, CommonArguments.IsTrue(values.GetAttribute("no_header_row")));
        AgateTable table = AgateCsvTableReader.Read(AgateCsvInput.FromLines([.. inputFile.Lines], inputFile.IsStandardInput), options, tester, warnings);
        AgateTablePrintLimits limits = new(
            Limit(values.GetAttribute("max_rows")),
            Limit(values.GetAttribute("max_columns")),
            Limit(values.GetAttribute("max_column_width")),
            Limit(values.GetAttribute("max_precision")) ?? 3);
        AgateTablePrinter.Print(table, streams.Output, limits, numberTruncation);
        return 0;
    }

    /// <summary>The arguments <c>get_column_types</c> reads (cli.py lines 352-389).</summary>
    private static CsvkitTypeArguments TypeArguments(CommonArguments values) => new(
        Blanks: CommonArguments.IsTrue(values.GetAttribute("blanks")),
        NullValues: [.. ((IEnumerable<object?>)values.GetAttribute("null_values")!).Cast<string>()],
        NoInference: CommonArguments.IsTrue(values.GetAttribute("no_inference")),
        Locale: (string)values.GetAttribute("locale")!,
        NoLeadingZeroes: CommonArguments.IsTrue(values.GetAttribute("no_leading_zeroes")),
        DateFormat: values.GetAttribute("date_format") as string,
        DatetimeFormat: values.GetAttribute("datetime_format") as string);

    /// <summary>A parsed integer limit, or <see langword="null"/>; a value past ±2^40 behaves as that bound does.</summary>
    private static long? Limit(object? value) =>
        value is BigInteger limit ? (long)BigInteger.Clamp(limit, -LimitBound, LimitBound) : null;

    /// <summary>The run's standard streams.</summary>
    private sealed record CsvlookStreams(TextReader Input, TextWriter Output, TextWriter Error);
}
