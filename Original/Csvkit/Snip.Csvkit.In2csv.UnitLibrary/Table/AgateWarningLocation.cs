namespace Snip.Csvkit.In2csv.Table;

/// <summary>A line of agate 1.14.2 that Python names as a warning's location, and its source text.</summary>
/// <param name="File">The module's path inside <c>site-packages</c>, such as <c>agate/utils.py</c>.</param>
/// <param name="Line">The line number.</param>
/// <param name="Source">The line's text, stripped.</param>
internal sealed record AgateWarningLocation(string File, int Line, string Source)
{
    /// <summary><c>agate/table/from_csv.py</c> line 83, where <c>from_csv</c> sniffs the dialect.</summary>
    public static AgateWarningLocation FromCsvSniff { get; } = new("agate/table/from_csv.py", 83, "kwargs['dialect'] = csv.Sniffer().sniff(sample)");

    /// <summary><c>agate/table/from_csv.py</c> line 104, where <c>from_csv</c> builds the table.</summary>
    public static AgateWarningLocation FromCsvTable { get; } = new("agate/table/from_csv.py", 104, "return Table(rows, column_names, column_types, row_names=row_names)");

    /// <summary><c>agate/table/from_object.py</c> line 93, where <c>from_object</c> builds the table.</summary>
    public static AgateWarningLocation FromObjectTable { get; } = new("agate/table/from_object.py", 93, "return Table(rows, column_names, row_names=row_names, column_types=column_types)");

    /// <summary><c>agate/utils.py</c> line 272, where <c>deduplicate</c> names an unnamed column.</summary>
    public static AgateWarningLocation UnnamedColumn { get; } = new("agate/utils.py", 272, "warn_unnamed_column(i, new_value)");

    /// <summary><c>agate/utils.py</c> line 288, where <c>deduplicate</c> renames a duplicate column.</summary>
    public static AgateWarningLocation DuplicateColumn { get; } = new("agate/utils.py", 288, "warn_duplicate_column(new_value, final_value)");
}
