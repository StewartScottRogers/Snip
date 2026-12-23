namespace Snip.Miller.Dsl.Evaluator.Runtime;

/// <summary>
/// The body of <c>for (k, v in ...)</c> and <c>for ((k1, k2), v in ...)</c>, as Go's
/// <c>ForLoopMultivariableNode</c>: each key name takes a map key (a string) or an array index (an
/// int, 1-up) one level deeper; the value name takes what is found at the last level. A
/// <c>break</c> at any level ends the whole loop.
/// </summary>
/// <param name="keyNames">The key names, outermost first.</param>
/// <param name="valueName">The value name.</param>
/// <param name="block">The loop's body.</param>
internal sealed class DslKeyedLoop(IReadOnlyList<string> keyNames, string valueName, DslStatementBlock block)
{
    /// <summary>Runs the loop over one level of a value.</summary>
    /// <param name="state">The program's state.</param>
    /// <param name="value">The value at this level: a map or array is looped over, anything else gives nothing.</param>
    /// <param name="depth">The level, 0 for the outermost key.</param>
    /// <returns>The <c>break</c> or <c>return</c> that ended the loop, or <see langword="null"/>.</returns>
    public DslBlockExit? Run(DslState state, MillerValue value, int depth)
    {
        foreach ((MillerValue key, MillerValue item) in Entries(value))
        {
            state.Locals.SetAtScope(keyNames[depth], key);
            DslBlockExit? exit = depth == keyNames.Count - 1
                ? this.RunBody(state, item)
                : DslCallStack.Run((Loop: this, State: state, Item: item, Depth: depth + 1), static step => step.Loop.Run(step.State, step.Item, step.Depth));
            if (exit is not null && exit.Kind != DslBlockExitKind.Continue)
            {
                return exit;
            }
        }

        return null;
    }

    private static IEnumerable<(MillerValue Key, MillerValue Item)> Entries(MillerValue value) => value.Kind switch
    {
        MillerValueKind.Map => value.MapValue.Select(field => (MillerValue.FromString(field.Key), field.Value)),
        MillerValueKind.Array => value.ArrayValue.Select((element, position) => (MillerValue.FromInt(position + 1), element)),
        _ => [],
    };

    private DslBlockExit? RunBody(DslState state, MillerValue item)
    {
        state.Locals.SetAtScope(valueName, item);
        return block.Execute(state);
    }
}
