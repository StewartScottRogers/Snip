using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// The state of builtin.jq's <c>_modify</c> as it updates one path after another: the changed value, and the paths to
/// delete at the end because their update gave nothing. As in jq, an update takes the state, which is <c>null</c>
/// until a result is put in it: an update that raises an error, or gives another output after its first (both only
/// seen when a <c>?//</c> recovers), goes on from <c>null</c>.
/// </summary>
/// <param name="input">The value to change.</param>
internal sealed class JqPathModification(JqValue input)
{
    private JqValue result = input;

    // Null once the state was taken and only a result was put back, which has no list of deletions.
    private List<JqValue>? deletions = [];

    /// <summary>Gets the state as the jq value <c>_modify</c> keeps: <c>[result, deletions]</c>.</summary>
    public JqArray State => deletions is null ? new JqArray([result]) : new JqArray([result, new JqArray(deletions)]);

    /// <summary>
    /// Sets the value at a path to the first output of an update of it, or marks the path for deletion when there is
    /// none. jq stops the update after its first output with a <c>break</c>, an error a <c>?//</c> in the update
    /// recovers from by giving its next alternative, whose output is then set too.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <param name="update">Makes the generator of the update for the value at the path.</param>
    /// <param name="breakToken">The error value that stops the update.</param>
    public void UpdatePath(JqValue path, Func<JqValue, JqGenerator<JqValue>> update, JqValue breakToken)
    {
        (JqValue Result, List<JqValue>? Deletions) taken = Take();
        JqDriver<JqValue> updates = new(new JqMappedOutputs<JqValue, JqValue>(update(JqPathEditing.GetPath(taken.Result, path)), updated =>
        {
            (JqValue Result, List<JqValue>? Deletions) state = taken;
            taken = (JqValue.Null, null);
            result = JqPathEditing.SetPath(state.Result, path, updated);
            deletions = state.Deletions;
            return result;
        }));
        do
        {
            if (!updates.TryNext(out _, out _))
            {
                result = taken.Result;
                deletions = taken.Deletions ?? [];
                deletions.Add(path);
                return;
            }
        }
        while (updates.RecoverDownstream(new JqError(breakToken)));
    }

    /// <summary>Gets the changed value with the marked paths deleted, together.</summary>
    public JqValue Finish() => JqPathEditing.DeletePaths(result, deletions is null ? JqValue.Null : new JqArray(deletions));

    private (JqValue Result, List<JqValue>? Deletions) Take()
    {
        (JqValue Result, List<JqValue>? Deletions) taken = (result, deletions);
        (result, deletions) = (JqValue.Null, null);
        return taken;
    }
}
