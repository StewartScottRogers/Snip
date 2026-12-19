namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// <c>ENV["NAME"]</c> as an assignment target, as Go's <c>EnvironmentVariableLvalueNode</c>: it sets
/// or unsets the process environment variable; setting <c>TZ</c> also changes the time zone the
/// time functions use.
/// </summary>
/// <param name="name">Gives the variable's name.</param>
internal sealed class DslEnvironmentAssignable(DslEvaluable name) : IDslAssignable
{
    /// <inheritdoc/>
    public void Assign(DslState state, MillerValue value)
    {
        MillerValue nameValue = name(state);
        if (nameValue.Kind == MillerValueKind.Absent)
        {
            return;
        }

        if (nameValue.Kind != MillerValueKind.String)
        {
            throw new DslRuntimeException($"assignments to ENV[...] must have string names; got {nameValue.TypeName} \"{state.Text.Of(nameValue)}\"");
        }

        string text = state.Text.Of(value);
        state.Environment.EnvironmentVariables.Set(nameValue.OutputText, text);
        if (nameValue.OutputText == "TZ")
        {
            state.Environment.FunctionContext.TzEnvironmentValue = text;
        }
    }

    /// <inheritdoc/>
    public void AssignIndexed(DslState state, MillerValue value, IReadOnlyList<MillerValue> indices) =>
        throw new DslRuntimeException("ENV[...] cannot be indexed");

    /// <inheritdoc/>
    public void Unassign(DslState state)
    {
        MillerValue nameValue = name(state);
        if (nameValue.Kind == MillerValueKind.String)
        {
            state.Environment.EnvironmentVariables.Unset(nameValue.OutputText);
        }
    }

    /// <inheritdoc/>
    public void UnassignIndexed(DslState state, IReadOnlyList<MillerValue> indices)
    {
    }
}
