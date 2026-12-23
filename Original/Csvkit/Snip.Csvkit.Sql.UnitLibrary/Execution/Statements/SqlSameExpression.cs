using Snip.Csvkit.Sql.Ast;
using Snip.Csvkit.Sql.Ast.Expressions;

namespace Snip.Csvkit.Sql.Execution.Statements;

/// <summary>Whether two expressions over one table's row are the same expression, as an upsert's target must be an index's (observed).</summary>
internal static class SqlSameExpression
{
    /// <summary>
    /// True when the trees are equal, however their columns are qualified or quoted and whatever the ASCII case of column
    /// and function names. That freedom reaches through operators, function arguments, CAST and COLLATE; any other node must be
    /// written alike.
    /// </summary>
    internal static bool In(SqlTable table, SqlExpression left, SqlExpression right) => left switch
    {
        SqlColumnExpression column => IsColumn(table, column, right),
        SqlBinaryExpression binary => IsBinary(table, binary, right),
        SqlUnaryExpression unary => IsUnary(table, unary, right),
        SqlFunctionCallExpression call => IsCall(table, call, right),
        _ => IsConversion(table, left, right),
    };

    private static bool IsColumn(SqlTable table, SqlColumnExpression left, SqlExpression right) =>
        right is SqlColumnExpression other && table.FindColumn(left.Name) == table.FindColumn(other.Name);

    private static bool IsUnary(SqlTable table, SqlUnaryExpression left, SqlExpression right) =>
        right is SqlUnaryExpression other && left.Operator == other.Operator && In(table, left.Operand, other.Operand);

    private static bool IsBinary(SqlTable table, SqlBinaryExpression left, SqlExpression right) =>
        right is SqlBinaryExpression other && left.Operator == other.Operator && In(table, left.Left, other.Left) && In(table, left.Right, other.Right);

    private static bool IsCall(SqlTable table, SqlFunctionCallExpression left, SqlExpression right) =>
        right is SqlFunctionCallExpression other
        && SqlNameComparer.Instance.Equals(left.Name, other.Name)
        && left.Arguments.Count == other.Arguments.Count
        && left.Arguments.Zip(other.Arguments).All(pair => In(table, pair.First, pair.Second));

    private static bool IsConversion(SqlTable table, SqlExpression left, SqlExpression right) => left switch
    {
        SqlCastExpression cast => right is SqlCastExpression other && cast.TypeName == other.TypeName && In(table, cast.Operand, other.Operand),
        SqlCollateExpression collate => IsCollate(table, collate, right),
        _ => left == right,
    };

    private static bool IsCollate(SqlTable table, SqlCollateExpression left, SqlExpression right) =>
        right is SqlCollateExpression other && SqlNameComparer.Instance.Equals(left.Collation, other.Collation) && In(table, left.Operand, other.Operand);
}
