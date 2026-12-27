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
/// <param name="cancellation">The cancellation of the run.</param>
internal sealed class JqPathModification(JqValue input, CancellationToken cancellation)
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
    /// <returns>The generator that makes the update as it runs; it has no outputs.</returns>
    public JqGenerator<JqPathModification> UpdatePath(JqValue path, Func<JqValue, JqGenerator<JqValue>> update, JqValue breakToken)
    {
        (JqValue Result, List<JqValue>? Deletions) taken = (result, deletions);
        (result, deletions) = (JqValue.Null, null);
        return new JqFirstOutputs<JqValue, JqPathModification>(
            update(JqPathEditing.GetPath(taken.Result, path, cancellation)),
            breakToken,
            updated =>
            {
                (JqValue Result, List<JqValue>? Deletions) state = taken;
                taken = (JqValue.Null, null);
                // builtin.jq sets at [0] + $p, one key more than the path, so its path limit is reached one key sooner.
                JqDepthLimit.Check(((JqArray)path).Elements.Count + 1, "Path too deep");
                result = JqPathEditing.SetPath(state.Result, path, updated, cancellation);
                deletions = state.Deletions;
            },
            () =>
            {
                result = taken.Result;
                deletions = taken.Deletions ?? [];
                deletions.Add(path);
            });
    }

    /// <summary>Gets the changed value with the marked paths deleted, together.</summary>
    public JqValue Finish() => JqPathEditing.DeletePaths(result, deletions is null ? JqValue.Null : new JqArray(deletions), cancellation);

}
