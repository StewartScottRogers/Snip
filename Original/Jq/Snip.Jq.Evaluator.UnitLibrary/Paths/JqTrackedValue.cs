using System.Collections.Immutable;
using Snip.Jq.Json.Values;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// One output of a filter run in jq's path mode: the value, the path jq has tracked so far, and the value found at
/// that path. The path still holds for the value only while the value is the very one found there, as jq checks
/// before each index, iteration and the end of <c>path(f)</c>.
/// </summary>
/// <param name="Value">The output value.</param>
/// <param name="Path">The keys followed from the input of <c>path(f)</c>.</param>
/// <param name="ValueAtPath">The value found by following <paramref name="Path"/>.</param>
internal sealed record JqTrackedValue(JqValue Value, ImmutableList<JqValue> Path, JqValue ValueAtPath)
{
    /// <summary>Gets the start of tracking: the input of <c>path(f)</c> at the empty path.</summary>
    public static JqTrackedValue Root(JqValue input) => new(input, [], input);

    /// <summary>Gets a value indicating whether the value is the one found at the path, so the path still holds.</summary>
    public bool IsIntact => JqValueIdentity.AreIdentical(Value, ValueAtPath);

    /// <summary>Gets the path as a jq array.</summary>
    public JqArray PathValue => new(Path);

    /// <summary>Gets another value with the same tracked path, as any filter that does not follow a path gives.</summary>
    public JqTrackedValue WithValue(JqValue value) => this with { Value = value };

    /// <summary>Gets the child found by following one more key.</summary>
    public JqTrackedValue Step(JqValue key, JqValue child) => new(child, Path.Add(key), child);

    /// <summary>Gets the value found by following several more keys.</summary>
    public JqTrackedValue StepAll(IEnumerable<JqValue> keys, JqValue found) => new(found, Path.AddRange(keys), found);
}
