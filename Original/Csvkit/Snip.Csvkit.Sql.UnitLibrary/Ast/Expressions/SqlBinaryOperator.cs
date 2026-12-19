namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>
/// The binary operators (sqlite.org <c>lang_expr.html</c> section 2). Alternative spellings share one member:
/// <c>=</c> and <c>==</c>; <c>&lt;&gt;</c> and <c>!=</c>; <c>IS</c> and <c>IS NOT DISTINCT FROM</c>; <c>IS NOT</c> and
/// <c>IS DISTINCT FROM</c>.
/// </summary>
public enum SqlBinaryOperator
{
    /// <summary><c>OR</c>.</summary>
    Or,

    /// <summary><c>AND</c>.</summary>
    And,

    /// <summary><c>=</c> or <c>==</c>.</summary>
    Equal,

    /// <summary><c>&lt;&gt;</c> or <c>!=</c>.</summary>
    NotEqual,

    /// <summary><c>IS</c> or <c>IS NOT DISTINCT FROM</c>; also <c>ISNULL</c> against a NULL right operand.</summary>
    Is,

    /// <summary><c>IS NOT</c> or <c>IS DISTINCT FROM</c>; also <c>NOTNULL</c> and <c>NOT NULL</c> against a NULL right operand.</summary>
    IsNot,

    /// <summary><c>&lt;</c>.</summary>
    Less,

    /// <summary><c>&lt;=</c>.</summary>
    LessOrEqual,

    /// <summary><c>&gt;</c>.</summary>
    Greater,

    /// <summary><c>&gt;=</c>.</summary>
    GreaterOrEqual,

    /// <summary><c>&amp;</c>.</summary>
    BitwiseAnd,

    /// <summary><c>|</c>.</summary>
    BitwiseOr,

    /// <summary><c>&lt;&lt;</c>.</summary>
    ShiftLeft,

    /// <summary><c>&gt;&gt;</c>.</summary>
    ShiftRight,

    /// <summary><c>+</c>.</summary>
    Add,

    /// <summary><c>-</c>.</summary>
    Subtract,

    /// <summary><c>*</c>.</summary>
    Multiply,

    /// <summary><c>/</c>.</summary>
    Divide,

    /// <summary><c>%</c>.</summary>
    Remainder,

    /// <summary><c>||</c>: string concatenation.</summary>
    Concatenate,

    /// <summary><c>-&gt;</c>: extracts a JSON subcomponent as JSON.</summary>
    ExtractJson,

    /// <summary><c>-&gt;&gt;</c>: extracts a JSON subcomponent as an SQL value.</summary>
    ExtractValue,
}
