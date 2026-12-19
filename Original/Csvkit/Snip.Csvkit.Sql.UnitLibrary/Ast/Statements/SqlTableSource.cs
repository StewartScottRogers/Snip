namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>What a FROM clause reads: a table, a subquery, a table-valued function or a join of two of these.</summary>
public abstract record SqlTableSource;
