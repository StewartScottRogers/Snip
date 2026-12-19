namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>A local variable as an assignment target: <c>x = ...</c>, or with a type, <c>int x = ...</c>, which declares it in the current block.</summary>
/// <param name="name">The variable's name.</param>
/// <param name="declaredType">The declared type for a declaration, or <see langword="null"/> for a plain assignment.</param>
internal sealed class DslLocalAssignable(string name, string? declaredType) : IDslAssignable
{
    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value)
    {
        if (declaredType is null)
        {
            state.Locals.Set(name, value);
            return;
        }

        state.Locals.DefineTyped(name, declaredType, value);
    }

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices) =>
        state.Locals.SetIndexed(name, indices, value);

    /// <inheritdoc/>
    public void Unassign(DslState state) => state.Locals.Unset(name);

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices) => state.Locals.UnsetIndexed(name, indices);
}
