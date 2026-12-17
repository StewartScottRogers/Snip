using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// The nodes that reach into values: <c>.[k]</c>, <c>.[a:b]</c> and <c>.[]</c>, and their <c>?</c> forms, which
/// drop any error the whole term raises.
/// </summary>
internal sealed partial class JqInterpreter
{
    private static IEnumerable<JqValue> Optionally(bool optional, IEnumerable<JqValue> outputs)
    {
        return optional ? JqGenerators.Catching(outputs, _ => []) : outputs;
    }

    private IEnumerable<JqValue> EvaluateIndex(JqIndex node, JqValue input, JqScope scope)
    {
        IEnumerable<JqValue> outputs = Evaluate(node.Key, input, scope)
            .SelectMany(key => Evaluate(node.Target, input, scope).Select(target => JqIndexing.Index(target, key)));
        return Optionally(node.Optional, outputs);
    }

    private IEnumerable<JqValue> EvaluateSlice(JqSlice node, JqValue input, JqScope scope)
    {
        IEnumerable<JqValue> outputs = JqGenerators.Combinations([Bound(node.From, input, scope), Bound(node.To, input, scope)])
            .SelectMany(bounds => Evaluate(node.Target, input, scope).Select(target => JqIndexing.Slice(target, bounds[0], bounds[1])));
        return Optionally(node.Optional, outputs);
    }

    private Func<IEnumerable<JqValue>> Bound(JqNode? bound, JqValue input, JqScope scope)
    {
        return bound is null ? () => [JqValue.Null] : Generator(bound, input, scope);
    }

    private IEnumerable<JqValue> EvaluateIterate(JqIterate node, JqValue input, JqScope scope)
    {
        return Optionally(node.Optional, Evaluate(node.Target, input, scope).SelectMany(JqIndexing.Iterate));
    }
}
