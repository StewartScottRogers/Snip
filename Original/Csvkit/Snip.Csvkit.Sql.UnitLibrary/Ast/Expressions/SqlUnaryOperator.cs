namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>The prefix operators (sqlite.org <c>lang_expr.html</c> section 2).</summary>
public enum SqlUnaryOperator
{
    /// <summary><c>-</c>: negation.</summary>
    Negate,

    /// <summary><c>+</c>: a no-op.</summary>
    Positive,

    /// <summary><c>~</c>: bitwise complement.</summary>
    BitwiseNot,

    /// <summary><c>NOT</c>: logical negation.</summary>
    Not,
}
