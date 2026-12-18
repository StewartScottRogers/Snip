namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// A redirected statement's target: the expression after <c>&gt;</c>, <c>&gt;&gt;</c> or <c>|</c>,
/// evaluated at each write, and the handlers it names (mlr 6.24.0's <c>redirectorTargetEvaluable</c>
/// and <c>outputHandlerManager</c>).
/// </summary>
/// <param name="manager">The statement's output handlers.</param>
/// <param name="target">The target's expression.</param>
internal sealed class DslRedirect(DslOutputHandlerManager manager, DslEvaluable target)
{
    /// <summary>Writes text to the target.</summary>
    /// <param name="state">The running program's state.</param>
    /// <param name="text">The text.</param>
    public void WriteText(DslState state, string text) => manager.WriteText(text, TargetName(state));

    /// <summary>Writes a record to the target.</summary>
    /// <param name="state">The running program's state.</param>
    /// <param name="record">The record.</param>
    /// <param name="flatten">Flattens a record for a format that wants it flat; <see langword="null"/> never flattens.</param>
    public void WriteRecord(DslState state, MillerMap record, Func<MillerMap, string, MillerMap>? flatten) =>
        manager.WriteRecord(record, this.TargetName(state), flatten);

    private string TargetName(DslState state)
    {
        MillerValue name = target(state);
        return name.Kind == MillerValueKind.String
            ? name.OutputText
            : throw new DslRuntimeException($"output redirection yielded {name.TypeName}, not string");
    }
}
