namespace Snip.Csvkit.Sql.Ast.Expressions;

/// <summary>The kinds of literal value (sqlite.org <c>lang_expr.html</c> section 3, "Literal Values").</summary>
public enum SqlLiteralKind
{
    /// <summary>The keyword <c>NULL</c>.</summary>
    Null,

    /// <summary>A decimal integer literal, such as <c>42</c>.</summary>
    Integer,

    /// <summary>A real literal, with a decimal point or an exponent, such as <c>1.5e3</c>.</summary>
    Real,

    /// <summary>A hexadecimal integer literal, such as <c>0x1F</c>.</summary>
    HexInteger,

    /// <summary>A 'string' literal.</summary>
    String,

    /// <summary>A BLOB literal, such as <c>x'0A1B'</c>.</summary>
    Blob,

    /// <summary>The keyword <c>CURRENT_TIME</c>.</summary>
    CurrentTime,

    /// <summary>The keyword <c>CURRENT_DATE</c>.</summary>
    CurrentDate,

    /// <summary>The keyword <c>CURRENT_TIMESTAMP</c>.</summary>
    CurrentTimestamp,
}
