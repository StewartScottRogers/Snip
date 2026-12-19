namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>One local variable: its type gate and its value, a copy of any map or array bound to it.</summary>
/// <param name="gate">The variable's name and declared type (<c>any</c> when untyped).</param>
internal sealed class DslLocalVariable(DslTypeGate gate)
{
    /// <summary>Gets the variable's name and declared type.</summary>
    public DslTypeGate Gate { get; } = gate;

    /// <summary>Gets or sets the value; <c>unset</c> makes it absent.</summary>
    public MillerValue Value { get; set; } = MillerValue.Absent;
}
