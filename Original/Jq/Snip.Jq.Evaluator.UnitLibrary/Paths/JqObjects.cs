using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>Reads an object's members in key order, for building a changed copy of it.</summary>
internal static class JqObjects
{
    /// <summary>Gets an object's keys and values in the order its keys were first set.</summary>
    public static IEnumerable<KeyValuePair<string, JqValue>> Members(JqObject value)
    {
        foreach (string key in value.Keys)
        {
            value.TryGetValue(key, out JqValue? member);
            yield return new(key, member!);
        }
    }
}
