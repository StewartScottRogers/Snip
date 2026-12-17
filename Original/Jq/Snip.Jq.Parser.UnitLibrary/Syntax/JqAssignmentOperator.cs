namespace Snip.Jq.Parser.Syntax;

/// <summary>
/// The operator of a <see cref="JqAssignment"/>.
/// </summary>
public enum JqAssignmentOperator
{
    /// <summary><c>=</c>.</summary>
    Assign,

    /// <summary><c>|=</c>.</summary>
    Update,

    /// <summary><c>+=</c>.</summary>
    Add,

    /// <summary><c>-=</c>.</summary>
    Subtract,

    /// <summary><c>*=</c>.</summary>
    Multiply,

    /// <summary><c>/=</c>.</summary>
    Divide,

    /// <summary><c>%=</c>.</summary>
    Modulo,

    /// <summary><c>//=</c>.</summary>
    Alternative,
}
