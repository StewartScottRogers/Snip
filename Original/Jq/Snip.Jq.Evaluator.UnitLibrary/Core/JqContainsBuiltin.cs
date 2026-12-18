using Snip.Jq.Evaluator.Catalogue;
using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Core;

/// <summary>
/// jq's <c>contains(b)</c> (<c>jv_contains</c>): a string holds b as a substring, an array holds something containing
/// each of b's elements, an object holds each of b's keys with a value containing b's, and any other value equals b.
/// The two must be of one kind (<c>true</c> and <c>false</c> are two kinds).
/// </summary>
internal sealed class JqContainsBuiltin : IJqBuiltin
{
    /// <inheritdoc/>
    public string Name => "contains";

    /// <inheritdoc/>
    public int Arity => 1;

    /// <inheritdoc/>
    public JqValue Invoke(JqValue input, IReadOnlyList<JqValue> arguments)
    {
        JqValue wanted = arguments[0];
        return SameKind(input, wanted)
            ? Contains(input, wanted) ? JqValue.True : JqValue.False
            : throw JqTypeErrors.For(input, wanted, "cannot have their containment checked");
    }

    private static bool SameKind(JqValue left, JqValue right)
    {
        return left.Kind == right.Kind && (left is not JqBoolean boolean || boolean.Value == ((JqBoolean)right).Value);
    }

    private static bool Contains(JqValue whole, JqValue part) => SameKind(whole, part) && whole switch
    {
        JqObject value => ((JqObject)part).Keys.All(key => value.TryGetValue(key, out JqValue? member) && Contains(member, Member((JqObject)part, key))),
        JqArray array => ((JqArray)part).Elements.All(wanted => array.Elements.Any(element => Contains(element, wanted))),
        JqString text => text.Value.Contains(((JqString)part).Value, StringComparison.Ordinal),
        _ => JqValueOrder.AreEqual(whole, part),
    };

    private static JqValue Member(JqObject value, string key)
    {
        value.TryGetValue(key, out JqValue? member);
        return member!;
    }
}
