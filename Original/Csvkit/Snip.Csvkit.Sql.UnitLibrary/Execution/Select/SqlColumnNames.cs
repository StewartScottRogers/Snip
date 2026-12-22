using System.Globalization;
using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;
using Snip.Csvkit.Sql.Storage;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>
/// The names SQLite gives result columns (<c>lang_select.html</c>, "The result set column names", which leaves them to
/// the implementation; every rule here observed from sqlite3 3.50.4).
/// </summary>
internal static class SqlColumnNames
{
    /// <summary>
    /// A result column's name: its alias; else, for a column of a FROM source, the column's declared name (<c>mixed</c>
    /// of a column declared <c>Mixed</c> is <c>Mixed</c>, <c>t.a</c> is <c>a</c>); else the expression as written.
    /// </summary>
    internal static string NameOf(SqlExpressionResultColumn column, SqlRelation relation) =>
        column.Alias ?? (column.Expression is SqlColumnExpression reference && relation.Find(reference) is SqlBoundColumn bound
            ? bound.Column.Name
            : column.Text);

    /// <summary>
    /// The column's name inside a FROM subquery: its alias; else a column reference's name as written, past any COLLATE
    /// (<c>t.A</c> is <c>A</c>, <c>a COLLATE nocase</c> is <c>a</c>), but <c>columnN</c> where an unquoted TRUE or FALSE
    /// is written, even when a column has that name; else the expression as written.
    /// </summary>
    /// <param name="column">The result column.</param>
    /// <param name="position">Its position in the result, from 1.</param>
    internal static string SourceNameOf(SqlExpressionResultColumn column, int position) =>
        column.Alias ?? (WithoutCollate(column.Expression) switch
        {
            SqlColumnExpression reference when IsTruthLiteral(reference) => string.Create(CultureInfo.InvariantCulture, $"column{position}"),
            SqlColumnExpression reference => reference.Name,
            _ => column.Text,
        });

    /// <summary>
    /// The column's name inside a view: as <see cref="SourceNameOf"/>, but a column of a FROM source has its declared name,
    /// past any COLLATE.
    /// </summary>
    /// <param name="column">The result column.</param>
    /// <param name="position">Its position in the result, from 1.</param>
    /// <param name="relation">The FROM clause's sources.</param>
    internal static string ViewNameOf(SqlExpressionResultColumn column, int position, SqlRelation relation) =>
        column.Alias is null && WithoutCollate(column.Expression) is SqlColumnExpression reference && !IsTruthLiteral(reference) && relation.Find(reference) is SqlBoundColumn bound
            ? bound.Column.Name
            : SourceNameOf(column, position);

    /// <summary>
    /// A FROM subquery's column names made unique without regard to ASCII case: a repeated name loses any <c>:digits</c>
    /// ending and takes <c>:1</c>, <c>:2</c> and so on, the first not yet taken (<c>a, a, a</c> are <c>a, a:1, a:2</c>;
    /// <c>x:</c> repeated is <c>x:1</c>). SQLite picks a random number past <c>:4</c>; here the count goes on.
    /// </summary>
    internal static string[] MakeUnique(IEnumerable<string> names)
    {
        List<string> unique = [];
        foreach (string name in names)
        {
            unique.Add(IsTaken(unique, name) ? Renamed(unique, name) : name);
        }

        return [.. unique];
    }

    private static string Renamed(List<string> taken, string name)
    {
        int colon = name.LastIndexOf(':');
        string stem = colon >= 0 && name[(colon + 1)..].All(char.IsAsciiDigit) ? name[..colon] : name;
        string candidate;
        int count = 0;
        do
        {
            count++;
            candidate = string.Create(CultureInfo.InvariantCulture, $"{stem}:{count}");
        }
        while (IsTaken(taken, candidate));

        return candidate;
    }

    private static bool IsTaken(List<string> taken, string name) => taken.Any(other => SqlNames.Match(other, name));

    private static bool IsTruthLiteral(SqlColumnExpression reference) => IsBareName(reference) && IsTruthWord(reference.Name);

    private static bool IsBareName(SqlColumnExpression reference) => reference.Schema is null && reference.Table is null && !reference.IsDoubleQuoted;

    private static bool IsTruthWord(string name) => SqlAsciiCase.ToUpper(name) is "TRUE" or "FALSE";

    /// <summary>The expression past any COLLATE operators around it.</summary>
    internal static SqlExpression WithoutCollate(SqlExpression expression) =>
        expression is SqlCollateExpression collate ? WithoutCollate(collate.Operand) : expression;
}
