using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;
using JqArrayValue = Snip.Jq.Json.Values.JqArray;
using JqObjectValue = Snip.Jq.Json.Values.JqObject;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// The filters that add to a path: <c>.[k]</c>, <c>.[a:b]</c> (whose path key is <c>{"start": a, "end": b}</c>),
/// <c>.[]</c> and <c>..</c>. Each first checks that what it reaches into is the value at the tracked path. As in jq,
/// <c>?</c> drops only the error of reaching in, not an invalid path nor an error from the target or the key.
/// </summary>
internal sealed partial class JqPathEvaluator
{
    /// <summary>Follows one key from a tracked value, after checking the value is the one at its path.</summary>
    public static JqTrackedValue Access(JqTrackedValue target, JqValue key)
    {
        return target.IsIntact ? target.Step(key, JqIndexing.Index(target.Value, key)) : throw JqPathErrors.InvalidAccess(key, target.Value);
    }

    private static JqGenerator<JqTrackedValue> Reach(JqTrackedValue target, JqValue key, bool optional, Func<JqValue> child)
    {
        if (!target.IsIntact)
        {
            throw JqPathErrors.InvalidAccess(key, target.Value);
        }

        JqValue value;
        try
        {
            value = child();
        }
        catch (JqError) when (optional)
        {
            return JqNoOutputs<JqTrackedValue>.Instance;
        }

        return new JqSingleOutput<JqTrackedValue>(target.Step(key, value));
    }

    private static IEnumerable<JqTrackedValue> Children(JqTrackedValue container, bool optional)
    {
        if (!container.IsIntact)
        {
            throw JqPathErrors.InvalidIteration(container.Value);
        }

        return container.Value switch
        {
            JqArrayValue array => array.Elements.Select((element, index) => container.Step(new JqNumber(index), element)),
            JqObjectValue members => JqObjects.Members(members).Select(member => container.Step(new Json.Values.JqString(member.Key), member.Value)),
            _ when optional => [],
            _ => throw new JqError($"Cannot iterate over {JqValueText.Describe(container.Value)}"),
        };
    }

    private static IEnumerable<JqTrackedValue> RecurseAll(JqTrackedValue input)
    {
        yield return input;
        foreach (JqTrackedValue descendant in Children(input, optional: true).SelectMany(RecurseAll))
        {
            yield return descendant;
        }
    }

    private JqFlatMap<JqValue, JqTrackedValue> EvaluateIndex(JqIndex node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue, JqTrackedValue>(
            interpreter.Generate(node.Key, input.Value, scope),
            key => new JqFlatMap<JqTrackedValue, JqTrackedValue>(
                Generate(node.Target, input, scope),
                target => Reach(target, key, node.Optional, () => JqIndexing.Index(target.Value, key))));
    }

    private JqFlatMap<JqValue[], JqTrackedValue> EvaluateSlice(JqSlice node, JqTrackedValue input, JqScope scope)
    {
        return new JqFlatMap<JqValue[], JqTrackedValue>(
            new JqCombinationOutputs([Bound(node.From, input.Value, scope), Bound(node.To, input.Value, scope)]),
            bounds => new JqFlatMap<JqTrackedValue, JqTrackedValue>(Generate(node.Target, input, scope), target => Reach(
                target,
                new JqObjectValue([new("start", bounds[0]), new("end", bounds[1])]),
                node.Optional,
                () => JqIndexing.Slice(target.Value, bounds[0], bounds[1]))));
    }

    private Func<JqGenerator<JqValue>> Bound(JqNode? bound, JqValue input, JqScope scope)
    {
        return bound is null ? () => new JqSingleOutput<JqValue>(JqValue.Null) : () => interpreter.Generate(bound, input, scope);
    }
}
