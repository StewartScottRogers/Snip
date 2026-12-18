namespace Snip.Csvkit.Csvjson.Table;

/// <summary>
/// A warning agate raises while csvjson builds its table, as CPython 3.14's default <c>showwarning</c> writes it
/// to standard error (<c>Lib/_py_warnings.py</c>, <c>_formatwarnmsg_impl</c>): the file and line of the frame
/// <c>stacklevel=2</c> names, the category, the message, then that line of source, stripped. The file is given
/// relative to the directory agate is installed in, since that directory differs from one installation to the next.
/// </summary>
/// <param name="File">The agate source file, such as <c>agate/utils.py</c>.</param>
/// <param name="Line">The line number in that file.</param>
/// <param name="Category">The warning class's name, such as <c>RuntimeWarning</c>.</param>
/// <param name="Message">The message.</param>
/// <param name="SourceLine">The text of that line, stripped.</param>
internal sealed record AgateWarning(string File, int Line, string Category, string Message, string SourceLine)
{
    /// <summary>Gets the two lines <c>showwarning</c> writes.</summary>
    public string Text => $"{File}:{Line}: {Category}: {Message}\n  {SourceLine}\n";

    /// <summary><c>warn_unnamed_column(i, new_value)</c> (agate/warns.py), called at agate/utils.py line 272.</summary>
    /// <param name="index">The column's index.</param>
    /// <param name="name">The letter name it gets.</param>
    /// <returns>The warning.</returns>
    public static AgateWarning UnnamedColumn(int index, string name) =>
        new("agate/utils.py", 272, "UnnamedColumnWarning", $"Column {index} has no name. Using \"{name}\".", "warn_unnamed_column(i, new_value)");

    /// <summary><c>warn_duplicate_column(new_value, final_value)</c> (agate/warns.py), called at agate/utils.py line 288.</summary>
    /// <param name="name">The repeated name.</param>
    /// <param name="rename">The name it gets.</param>
    /// <returns>The warning.</returns>
    public static AgateWarning DuplicateColumn(string name, string rename) =>
        new("agate/utils.py", 288, "DuplicateColumnWarning", $"Column name \"{name}\" already exists in Table. Column will be renamed to \"{rename}\".", "warn_duplicate_column(new_value, final_value)");

    /// <summary><c>Sniffer.sniff</c>'s warning (agate/csv_py3.py line 152), called at agate/table/from_csv.py line 83.</summary>
    /// <param name="message">The text after <c>Error sniffing CSV dialect: </c>, as agate's sniffer gives it whole.</param>
    /// <returns>The warning.</returns>
    public static AgateWarning SniffingFailed(string message) =>
        new("agate/table/from_csv.py", 83, "RuntimeWarning", message, "kwargs['dialect'] = csv.Sniffer().sniff(sample)");

    /// <summary><c>Table.__init__</c>'s warning when there are no column names (agate/table/__init__.py line 90), called at agate/table/from_csv.py line 104.</summary>
    /// <param name="names">The letter names, as <c>str(tuple)</c> prints them.</param>
    /// <returns>The warning.</returns>
    public static AgateWarning ColumnNamesNotSpecified(IReadOnlyList<string> names)
    {
        string tuple = "(" + string.Join(", ", names.Select(name => $"'{name}'")) + (names.Count == 1 ? ",)" : ")");
        return new("agate/table/from_csv.py", 104, "RuntimeWarning", $"Column names not specified. \"{tuple}\" will be used as names.", "return Table(rows, column_names, column_types, row_names=row_names)");
    }
}
