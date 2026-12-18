using Snip.Jq.Evaluator.Engine;
using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Paths;

/// <summary>
/// Destructuring in path mode. jq takes each part of a destructured value with an ordinary index, so in path mode
/// each part follows a path and is checked like any index: an array pattern's elements from the last to the first,
/// an object pattern's entries in order, each on the whole value at whatever path the part before left.
/// </summary>
internal static class JqPathPatterns
{
    /// <summary>Binds a pattern to a tracked value, yielding one binding per output of the object pattern's keys.</summary>
    public static IEnumerable<JqTrackedBinding> Bind(JqInterpreter interpreter, JqPattern pattern, JqTrackedValue value, JqScope scope)
    {
        foreach (JqTrackedBinding bound in BindPattern(interpreter, pattern, value, scope))
        {
            yield return bound;
        }
    }

    /// <summary>Binds the first of several <c>?//</c> patterns whose binding raises no error; the last one's error propagates.</summary>
    public static IEnumerable<JqTrackedBinding> BindFirstMatching(JqInterpreter interpreter, IReadOnlyList<JqPattern> patterns, JqTrackedValue value, JqScope scope)
    {
        for (int index = 0; index < patterns.Count - 1; index++)
        {
            List<JqTrackedBinding>? bindings = TryBindAll(interpreter, patterns[index], value, scope);
            if (bindings is not null)
            {
                return bindings;
            }
        }

        return Bind(interpreter, patterns[^1], value, scope);
    }

    private static List<JqTrackedBinding>? TryBindAll(JqInterpreter interpreter, JqPattern pattern, JqTrackedValue value, JqScope scope)
    {
        try
        {
            return [.. Bind(interpreter, pattern, value, scope)];
        }
        catch (JqError)
        {
            return null;
        }
    }

    private static IEnumerable<JqTrackedBinding> BindPattern(JqInterpreter interpreter, JqPattern pattern, JqTrackedValue value, JqScope scope) => pattern switch
    {
        JqVariablePattern variable => [new(scope.WithVariable(variable.Name, value.Value), value)],
        JqArrayPattern array => BindElements(interpreter, array.Elements, array.Elements.Count - 1, value, scope),
        _ => BindMembers(interpreter, ((JqObjectPattern)pattern).Entries, 0, value, scope),
    };

    private static IEnumerable<JqTrackedBinding> BindElements(JqInterpreter interpreter, IReadOnlyList<JqPattern> elements, int index, JqTrackedValue value, JqScope scope)
    {
        if (index < 0)
        {
            return [new(scope, value)];
        }

        JqTrackedValue element = JqPathEvaluator.Access(value, new JqNumber(index));
        return Bind(interpreter, elements[index], element, scope)
            .SelectMany(bound => BindElements(interpreter, elements, index - 1, bound.Tracked.WithValue(value.Value), bound.Scope));
    }

    private static IEnumerable<JqTrackedBinding> BindMembers(JqInterpreter interpreter, IReadOnlyList<JqObjectPatternEntry> entries, int index, JqTrackedValue value, JqScope scope)
    {
        if (index == entries.Count)
        {
            return [new(scope, value)];
        }

        JqObjectPatternEntry entry = entries[index];
        return interpreter.Evaluate(entry.Key, value.Value, scope)
            .SelectMany(key => BindMember(interpreter, entry, JqPathEvaluator.Access(value, key), scope))
            .SelectMany(bound => BindMembers(interpreter, entries, index + 1, bound.Tracked.WithValue(value.Value), bound.Scope));
    }

    private static IEnumerable<JqTrackedBinding> BindMember(JqInterpreter interpreter, JqObjectPatternEntry entry, JqTrackedValue member, JqScope scope)
    {
        JqScope named = entry.Variable is null ? scope : scope.WithVariable(entry.Variable, member.Value);
        return entry.Value is null ? [new(named, member)] : Bind(interpreter, entry.Value, member, named);
    }
}
