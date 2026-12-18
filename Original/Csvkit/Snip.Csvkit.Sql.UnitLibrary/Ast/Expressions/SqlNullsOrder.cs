namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>Where an ordering term puts NULLs (sqlite.org <c>lang_select.html</c> section 4, "The ORDER BY clause").</summary>
public enum SqlNullsOrder
{
    /// <summary>No <c>NULLS</c> clause: NULLs sort first ascending and last descending.</summary>
    Default,

    /// <summary><c>NULLS FIRST</c>.</summary>
    First,

    /// <summary><c>NULLS LAST</c>.</summary>
    Last,
}
