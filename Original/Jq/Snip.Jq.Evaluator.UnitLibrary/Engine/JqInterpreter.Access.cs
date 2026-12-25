using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that reach into values: <c>.[k]</c>, <c>.[a:b]</c> and <c>.[]</c>, and their <c>?</c> forms, which
/// drop only the error of reaching in, not an error from the target or the key.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static JqGenerator<JqValue> Reach(bool optional, JqGenerator<JqValue> targets, Func<JqValue, JqValue> child)
    {
        return optional
            ? new JqFlatMap<JqValue, JqValue>(targets, target => ChildOrNone(target, child))
            : new JqMappedOutputs<JqValue, JqValue>(targets, child);
    }

    private static JqGenerator<JqValue> ChildOrNone(JqValue target, Func<JqValue, JqValue> child)
    {
        try
        {
            return new JqSingleOutput<JqValue>(child(target));
        }
        catch (JqError)
        {
            return JqNoOutputs<JqValue>.Instance;
        }
    }

    private static JqGenerator<JqValue> Children(bool optional, JqValue container)
    {
        return optional && container is not (Json.Values.JqArray or Json.Values.JqObject)
            ? JqNoOutputs<JqValue>.Instance
            : new JqEnumeratedOutputs<JqValue>(() => JqIndexing.Iterate(container));
    }

    private JqFlatMap<JqValue, JqValue> EvaluateIndex(JqIndex node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(
            Generate(node.Key, input, scope),
            key => Reach(node.Optional, Generate(node.Target, input, scope), target => JqIndexing.Index(target, key, Cancellation)));
    }

    private JqFlatMap<JqValue[], JqValue> EvaluateSlice(JqSlice node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue[], JqValue>(
            new JqCombinationOutputs([Bound(node.From, input, scope), Bound(node.To, input, scope)]),
            bounds => Reach(node.Optional, Generate(node.Target, input, scope), target => JqIndexing.Slice(target, bounds[0], bounds[1])));
    }

    private Func<JqGenerator<JqValue>> Bound(JqNode? bound, JqValue input, JqScope scope)
    {
        return bound is null ? () => new JqSingleOutput<JqValue>(JqValue.Null) : Generator(bound, input, scope);
    }

    private JqFlatMap<JqValue, JqValue> EvaluateIterate(JqIterate node, JqValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqValue>(Generate(node.Target, input, scope), target => Children(node.Optional, target));
    }
}
