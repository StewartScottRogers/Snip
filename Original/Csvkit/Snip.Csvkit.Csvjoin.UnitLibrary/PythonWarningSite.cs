namespace Snip.Csvkit.Csvjoin;

/// <summary>
/// The place Python reports a warning from (the frame <c>stacklevel</c> picks): the module's file, the line and the
/// line's source.
/// </summary>
/// <param name="FileName">The file, from the package directory: the install path before it differs per machine (ADR-0133).</param>
/// <param name="LineNumber">The line in agate 1.14.2's source.</param>
/// <param name="SourceLine">The line's source, stripped, as <c>linecache</c> gives it.</param>
internal sealed record PythonWarningSite(string FileName, int LineNumber, string SourceLine)
{
    /// <summary><c>utils.deduplicate</c> calling <c>warn_unnamed_column</c> (agate/utils.py line 272).</summary>
    public static PythonWarningSite UnnamedColumn { get; } = new("agate/utils.py", 272, "warn_unnamed_column(i, new_value)");

    /// <summary><c>utils.deduplicate</c> calling <c>warn_duplicate_column</c> (agate/utils.py line 288).</summary>
    public static PythonWarningSite DuplicateColumn { get; } = new("agate/utils.py", 288, "warn_duplicate_column(new_value, final_value)");

    /// <summary><c>from_csv</c> calling <c>Sniffer().sniff</c> (agate/table/from_csv.py line 83).</summary>
    public static PythonWarningSite Sniff { get; } = new("agate/table/from_csv.py", 83, "kwargs['dialect'] = csv.Sniffer().sniff(sample)");

    /// <summary><c>from_csv</c> calling <c>Table(...)</c>, whose <c>__init__</c> warns of missing column names (agate/table/from_csv.py line 104).</summary>
    public static PythonWarningSite TableWithoutColumnNames { get; } = new("agate/table/from_csv.py", 104, "return Table(rows, column_names, column_types, row_names=row_names)");
}
