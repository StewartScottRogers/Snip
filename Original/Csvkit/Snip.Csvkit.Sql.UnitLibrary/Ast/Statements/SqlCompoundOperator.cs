namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The compound select operators (sqlite.org <c>lang_select.html</c> section 3).</summary>
public enum SqlCompoundOperator
{
    /// <summary><c>UNION</c>.</summary>
    Union,

    /// <summary><c>UNION ALL</c>.</summary>
    UnionAll,

    /// <summary><c>INTERSECT</c>.</summary>
    Intersect,

    /// <summary><c>EXCEPT</c>.</summary>
    Except,
}
