namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>What may stand on the left of <c>=</c> or after <c>unset</c>: a field, an out-of-stream variable, a local, <c>ENV[...]</c>.</summary>
internal interface IDslAssignable
{
    /// <summary>Writes a value.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="value">The value, never absent.</param>
    void Assign(DslState state, MillerValue value);

    /// <summary>Writes a value inside the map or array this names.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="value">The value, never absent.</param>
    /// <param name="indices">The indices, at least one.</param>
    void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices);

    /// <summary>Removes what this names.</summary>
    /// <param name="state">The program's state.</param>
    void Unassign(DslState state);

    /// <summary>Removes inside the map or array this names.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="indices">The indices, at least one.</param>
    void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices);
}
