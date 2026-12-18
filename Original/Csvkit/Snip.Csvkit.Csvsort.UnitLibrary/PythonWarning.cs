namespace Snip.Csvkit.Csvsort;

/// <summary>
/// One warning agate raises with <c>warnings.warn</c>, as CPython 3.14's default <c>warnings.showwarning</c>
/// writes it to standard error (<c>Lib/_py_warnings.py</c>, <c>_formatwarnmsg_impl</c>):
/// <c>{filename}:{lineno}: {category}: {message}</c>, then the source line, stripped and indented by two spaces.
/// The file name is the module's path under <c>site-packages</c>, since the install prefix differs per machine.
/// </summary>
/// <param name="FileName">The agate module the warning is attributed to (after <c>stacklevel</c>).</param>
/// <param name="LineNumber">The line in that module.</param>
/// <param name="Category">The warning class's name.</param>
/// <param name="SourceLine">The source line, stripped.</param>
internal sealed record PythonWarning(string FileName, int LineNumber, string Category, string SourceLine)
{
    /// <summary>agate's <c>Sniffer.sniff</c> warning (<c>agate/csv_py3.py</c> line 152, <c>stacklevel=2</c>): attributed to <c>from_csv</c> line 83.</summary>
    public static readonly PythonWarning SniffError = new("agate/table/from_csv.py", 83, "RuntimeWarning", "kwargs['dialect'] = csv.Sniffer().sniff(sample)");

    /// <summary><c>Table.__init__</c>'s warning when no column names are given (<c>agate/table/__init__.py</c> lines 90-91, <c>stacklevel=2</c>): attributed to <c>from_csv</c> line 104.</summary>
    public static readonly PythonWarning ColumnNamesNotSpecified = new("agate/table/from_csv.py", 104, "RuntimeWarning", "return Table(rows, column_names, column_types, row_names=row_names)");

    /// <summary><c>warn_unnamed_column</c> (<c>agate/warns.py</c> lines 43-47, <c>stacklevel=2</c>): attributed to <c>deduplicate</c> (<c>agate/utils.py</c> line 272).</summary>
    public static readonly PythonWarning UnnamedColumn = new("agate/utils.py", 272, "UnnamedColumnWarning", "warn_unnamed_column(i, new_value)");

    /// <summary><c>warn_duplicate_column</c> (<c>agate/warns.py</c> lines 28-32, <c>stacklevel=2</c>): attributed to <c>deduplicate</c> (<c>agate/utils.py</c> line 288).</summary>
    public static readonly PythonWarning DuplicateColumn = new("agate/utils.py", 288, "DuplicateColumnWarning", "warn_duplicate_column(new_value, final_value)");

    /// <summary>The text <c>showwarning</c> writes for <paramref name="message"/>.</summary>
    /// <param name="message">The warning's message.</param>
    /// <returns>Two lines, each ending in <c>\n</c>.</returns>
    public string Format(string message) => $"{FileName}:{LineNumber}: {Category}: {message}\n  {SourceLine}\n";
}
