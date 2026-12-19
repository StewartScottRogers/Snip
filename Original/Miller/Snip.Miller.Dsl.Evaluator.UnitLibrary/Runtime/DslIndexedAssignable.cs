namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// An indexed assignment target, <c>base[i][j]</c> or <c>base.key</c>, as Go's <c>IndexedLvalueNode</c>:
/// an absent index makes the assignment do nothing, and one array index stands for a list of indices.
/// </summary>
/// <param name="baseTarget">The target indexed into.</param>
/// <param name="indices">Give the indices, outermost first.</param>
internal sealed class DslIndexedAssignable(IDslAssignable baseTarget, IReadOnlyList<DslEvaluable> indices) : IDslAssignable
{
    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value)
    {
        List<MillerValue> values = [.. indices.Select(index => index(state))];
        if (values.Any(index => index.Kind == MillerValueKind.Absent))
        {
            return;
        }

        IReadOnlyList<MillerValue> flattened = values.Count == 1 && values[0].Kind == MillerValueKind.Array ? values[0].ArrayValue : values;
        baseTarget.AssignIndexed(state, value, flattened);
    }

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices)
    {
    }

    /// <inheritdoc/>
    public void Unassign(DslState state) => baseTarget.UnassignIndexed(state, [.. indices.Select(index => index(state))]);

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices)
    {
    }
}
