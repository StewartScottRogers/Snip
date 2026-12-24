using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;
using Snip.Csvkit.Sql.Ast.Statements;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>A column constraint written as SQL (<c>lang_createtable.html</c>) that parses back to the same constraint.</summary>
internal static class SqlColumnConstraintText
{
    private static readonly Dictionary<SqlUnaryOperator, string> Signs = new()
    {
        [SqlUnaryOperator.Negate] = "-",
        [SqlUnaryOperator.Positive] = "+",
    };

    /// <summary>The constraint's text, with its <c>CONSTRAINT name</c>.</summary>
    /// <exception cref="SqlException">It is a generated column's, or a DEFAULT that is not a literal or a signed literal.</exception>
    internal static string Of(SqlColumnConstraint constraint) =>
        constraint.Name is null ? Unnamed(constraint) : $"CONSTRAINT {SqlNameText.Of(constraint.Name)} {Unnamed(constraint)}";

    private static string Unnamed(SqlColumnConstraint constraint) => constraint switch
    {
        SqlPrimaryKeyColumnConstraint primaryKey => PrimaryKey(primaryKey),
        SqlNotNullColumnConstraint notNull => "NOT NULL" + OnConflict(notNull.OnConflict),
        SqlUniqueColumnConstraint unique => "UNIQUE" + OnConflict(unique.OnConflict),
        _ => ValueConstraint(constraint),
    };

    private static string ValueConstraint(SqlColumnConstraint constraint) => constraint switch
    {
        SqlCheckColumnConstraint check => $"CHECK ({check.Text})",
        SqlDefaultColumnConstraint value => "DEFAULT " + Default(value.Value),
        SqlCollateColumnConstraint collate => "COLLATE " + SqlNameText.Of(collate.Collation),
        SqlReferencesColumnConstraint references => References(references.References),
        _ => throw new SqlException("a generated column without its CREATE TABLE text is not supported yet"),
    };

    private static string PrimaryKey(SqlPrimaryKeyColumnConstraint primaryKey) =>
        "PRIMARY KEY"
        + (primaryKey.Direction == SqlSortDirection.Descending ? " DESC" : string.Empty)
        + OnConflict(primaryKey.OnConflict)
        + (primaryKey.IsAutoincrement ? " AUTOINCREMENT" : string.Empty);

    private static string OnConflict(SqlConflictResolution? resolution) =>
        resolution is null ? string.Empty : $" ON CONFLICT {resolution.Value.ToString().ToUpperInvariant()}";

    private static string References(SqlForeignKeyReference references) =>
        "REFERENCES "
        + SqlNameText.Of(references.Table)
        + (references.Columns.Count == 0 ? string.Empty : $"({string.Join(',', references.Columns.Select(SqlNameText.Of))})");

    private static string Default(SqlExpression value) => value switch
    {
        SqlLiteralExpression literal => Literal(literal),
        SqlUnaryExpression { Operand: SqlLiteralExpression literal } signed when Signs.TryGetValue(signed.Operator, out string? sign) => sign + Literal(literal),
        _ => throw new SqlException("a DEFAULT expression without its CREATE TABLE text is not supported yet"),
    };

    private static string Literal(SqlLiteralExpression literal) => literal.Kind switch
    {
        SqlLiteralKind.String => $"'{literal.Value.Replace("'", "''", StringComparison.Ordinal)}'",
        SqlLiteralKind.Blob => $"x'{literal.Value}'",
        _ => literal.Value,
    };
}
