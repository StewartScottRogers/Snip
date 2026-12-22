using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>jq's <c>reduce</c> loop, shared by both evaluation modes and by <c>a = b</c>, which builtin.jq defines with it.</summary>
internal static class JqFolding
{
    /// <summary>
    /// Runs an update for each item of a source, on the state the one before left. As in jq, the update takes the
    /// state, leaving <c>null</c> until it gives an output: so an update with no output leaves <c>null</c>, and so does one
    /// that raises an error the source recovers from (<c>?//</c>).
    /// </summary>
    /// <returns>The last state.</returns>
    public static JqValue Fold<T>(JqGenerator<T> source, JqValue initial, Func<JqValue, T, JqGenerator<JqValue>> update)
    {
        JqValue state = initial;
        JqDriver<JqValue> states = new(new JqFlatMap<T, JqValue>(source, item =>
        {
            JqValue taken = state;
            state = JqValue.Null;
            return update(taken, item);
        }));
        while (states.TryNext(out JqValue? updated, out _))
        {
            state = updated;
        }

        return state;
    }
}
