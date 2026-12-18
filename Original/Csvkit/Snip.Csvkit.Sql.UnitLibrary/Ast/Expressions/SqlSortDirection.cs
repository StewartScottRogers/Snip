namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>The direction of an ordering term or indexed column.</summary>
public enum SqlSortDirection
{
    /// <summary><c>ASC</c>, the default.</summary>
    Ascending,

    /// <summary><c>DESC</c>.</summary>
    Descending,
}
