namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>One common table expression of a <c>WITH</c> clause: <c>name [(columns)] AS [[NOT] MATERIALIZED] (select)</c>.</summary>
/// <param name="Name">The name, without quotes.</param>
/// <param name="Columns">The column names, or empty when none are given.</param>
/// <param name="Materialization">The materialization hint.</param>
/// <param name="Select">The SELECT that defines it.</param>
public sealed record SqlCommonTableExpression(string Name, SqlList<string> Columns, SqlMaterialization Materialization, SqlSelectStatement Select);
