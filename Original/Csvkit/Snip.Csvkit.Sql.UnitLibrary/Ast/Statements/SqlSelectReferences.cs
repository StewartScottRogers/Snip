namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>What a view's SELECT reads, subqueries included, and how deeply it nests: what checking a view needs without walking its tree.</summary>
/// <param name="Read">
/// Each place that reads a table or view, one entry a place; not a common table expression's name, nor what is read only by a
/// common table expression that nothing reads, which SQLite leaves alone too (observed).
/// </param>
/// <param name="Named">Every table, view and table-valued function named, read or not.</param>
/// <param name="TreeDepth">The most that expressions standing in one another's subqueries come to, as SQLite counts them (ADR-0178).</param>
/// <param name="Levels">How deep the SELECT nests in this library's own count (ADR-0178).</param>
public sealed record SqlSelectReferences(SqlList<SqlTableUse> Read, SqlList<SqlQualifiedName> Named, int TreeDepth, int Levels);
