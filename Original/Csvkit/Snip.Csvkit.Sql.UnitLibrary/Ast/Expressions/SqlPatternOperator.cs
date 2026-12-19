namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>The pattern-matching operators (sqlite.org <c>lang_expr.html</c> section 5, "The LIKE, GLOB, REGEXP, MATCH, and extract operators").</summary>
public enum SqlPatternOperator
{
    /// <summary><c>LIKE</c>.</summary>
    Like,

    /// <summary><c>GLOB</c>.</summary>
    Glob,

    /// <summary><c>REGEXP</c>.</summary>
    Regexp,

    /// <summary><c>MATCH</c>.</summary>
    Match,
}
