namespace Snip.Csvkit.Sql.Ast.Statements;

/// <summary>The join operators (sqlite.org <c>lang_select.html</c> section 2, <c>syntax/join-operator.html</c>).</summary>
public enum SqlJoinKind
{
    /// <summary>A comma between two sources.</summary>
    Comma,

    /// <summary><c>JOIN</c> or <c>INNER JOIN</c>.</summary>
    Inner,

    /// <summary><c>CROSS JOIN</c>.</summary>
    Cross,

    /// <summary><c>LEFT [OUTER] JOIN</c>.</summary>
    Left,

    /// <summary><c>RIGHT [OUTER] JOIN</c>.</summary>
    Right,

    /// <summary><c>FULL [OUTER] JOIN</c>.</summary>
    Full,
}
