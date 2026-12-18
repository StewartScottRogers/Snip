using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that reach into values: <c>.[k]</c>, <c>.[a:b]</c> and <c>.[]</c>, and their <c>?</c> forms, which
/// drop any error the whole term raises.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static JqGenerator<JqValue> Optionally(bool optional, JqGenerator<JqValue> outputs)
    {
        return optional ? new JqCatchingGenerator<JqValue>(outputs, _ => JqNoOutputs<JqValue>.Instance) : outputs;
    }

    private JqGenerator<JqValue> EvaluateIndex(JqIndex node, JqValue input, JqScope scope)
    {
        JqFlatMap<JqValue, JqValue> outputs = new(
            Generate(node.Key, input, scope),
            key => new JqMappedOutputs<JqValue, JqValue>(Generate(node.Target, input, scope), target => JqIndexing.Index(target, key)));
        return Optionally(node.Optional, outputs);
    }

    private JqGenerator<JqValue> EvaluateSlice(JqSlice node, JqValue input, JqScope scope)
    {
        JqFlatMap<JqValue[], JqValue> outputs = new(
            new JqCombinationOutputs([Bound(node.From, input, scope), Bound(node.To, input, scope)]),
            bounds => new JqMappedOutputs<JqValue, JqValue>(Generate(node.Target, input, scope), target => JqIndexing.Slice(target, bounds[0], bounds[1])));
        return Optionally(node.Optional, outputs);
    }

    private Func<JqGenerator<JqValue>> Bound(JqNode? bound, JqValue input, JqScope scope)
    {
        return bound is null ? () => new JqSingleOutput<JqValue>(JqValue.Null) : Generator(bound, input, scope);
    }

    private JqGenerator<JqValue> EvaluateIterate(JqIterate node, JqValue input, JqScope scope)
    {
        JqFlatMap<JqValue, JqValue> outputs = new(
            Generate(node.Target, input, scope),
            target => new JqEnumeratedOutputs<JqValue>(() => JqIndexing.Iterate(target)));
        return Optionally(node.Optional, outputs);
    }
}
