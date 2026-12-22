using System.Text;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>
/// The CREATE TABLE text of a table made without one: by <c>CREATE TABLE ... AS SELECT</c>, laid out as SQLite lays it
/// out (observed), or from a list of column definitions, laid out the same way with their constraints.
/// </summary>
internal static class SqlCreateTableText
{
    // Observed: the text is on one line while the names' UTF-8 bytes (a double quote counting twice) and 7 more for each
    // column come to at most 47; types do not count. "t" with one column of 39 letters is, with 40 is not.
    private const int LongestOneLineWeight = 47;

    private const int WeightOfAColumn = 7;

    /// <summary>The text of a table with these columns.</summary>
    /// <exception cref="SqlException">A constraint cannot be written (<see cref="SqlColumnConstraintText"/>).</exception>
    internal static string Of(string table, IReadOnlyList<SqlColumnDefinition> columns)
    {
        bool isOneLine = WeightOf(table) + columns.Sum(column => WeightOf(column.Name) + WeightOfAColumn) <= LongestOneLineWeight;
        (string open, string separator, string close) = isOneLine ? ("(", ",", ")") : ("(\n  ", ",\n  ", "\n)");
        return $"CREATE TABLE {SqlNameText.Of(table)}{open}{string.Join(separator, columns.Select(ColumnText))}{close}";
    }

    private static int WeightOf(string name) => Encoding.UTF8.GetByteCount(name) + name.Count(character => character == '"');

    private static string ColumnText(SqlColumnDefinition column)
    {
        string type = column.TypeName.Length == 0 ? string.Empty : " " + column.TypeName;
        return SqlNameText.Of(column.Name) + type + string.Concat(column.Constraints.Select(constraint => " " + SqlColumnConstraintText.Of(constraint)));
    }
}
