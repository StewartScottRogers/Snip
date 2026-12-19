namespace Snip.Csvkit.Agate.Table;

/// <summary>
/// The place CPython reports one of agate's warnings from (the frame <c>stacklevel=2</c> picks): the module's file,
/// the line and that line's source, stripped as <c>linecache</c> gives it. The file is named from the package
/// directory (<c>agate/utils.py</c>), since the install path before it differs from one machine to the next.
/// </summary>
/// <param name="File">The module's file, from the package directory.</param>
/// <param name="Line">The line number.</param>
/// <param name="Source">The line's source, stripped.</param>
public sealed record AgateWarningSite(string File, int Line, string Source)
{
    /// <summary>Gets <c>utils.deduplicate</c> calling <c>warn_unnamed_column</c> (agate/utils.py line 272).</summary>
    public static AgateWarningSite UnnamedColumn { get; } = new("agate/utils.py", 272, "warn_unnamed_column(i, new_value)");

    /// <summary>Gets <c>utils.deduplicate</c> calling <c>warn_duplicate_column</c> (agate/utils.py line 288).</summary>
    public static AgateWarningSite DuplicateColumn { get; } = new("agate/utils.py", 288, "warn_duplicate_column(new_value, final_value)");

    /// <summary>Gets <c>from_csv</c> calling agate's <c>Sniffer().sniff</c>, which warns when sniffing fails (agate/table/from_csv.py line 83).</summary>
    public static AgateWarningSite FromCsvSniff { get; } = new("agate/table/from_csv.py", 83, "kwargs['dialect'] = csv.Sniffer().sniff(sample)");

    /// <summary>Gets <c>from_csv</c> calling <c>Table(...)</c>, whose <c>__init__</c> warns of missing column names (agate/table/from_csv.py line 104).</summary>
    public static AgateWarningSite FromCsvTable { get; } = new("agate/table/from_csv.py", 104, "return Table(rows, column_names, column_types, row_names=row_names)");

    /// <summary>Gets <c>from_object</c> calling <c>Table(...)</c> (agate/table/from_object.py line 93).</summary>
    public static AgateWarningSite FromObjectTable { get; } = new("agate/table/from_object.py", 93, "return Table(rows, column_names, row_names=row_names, column_types=column_types)");
}
