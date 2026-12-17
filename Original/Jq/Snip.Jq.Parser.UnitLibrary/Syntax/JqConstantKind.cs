namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// What a <see cref="JqConstant"/> is.
/// </summary>
public enum JqConstantKind
{
    /// <summary>A number literal.</summary>
    Number,

    /// <summary><c>true</c>.</summary>
    True,

    /// <summary><c>false</c>.</summary>
    False,

    /// <summary><c>null</c>.</summary>
    Null,
}
