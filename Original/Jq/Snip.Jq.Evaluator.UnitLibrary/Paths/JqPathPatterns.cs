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
    /// <summary>
    /// Binds the first of one or more <c>?//</c> patterns to a tracked value, giving one binding per output of the
    /// object pattern's keys, and the next pattern in its place on an error, as <see cref="JqPatterns"/> does.
    /// </summary>
    public static JqGenerator<JqTrackedBinding> Bind(JqInterpreter interpreter, IReadOnlyList<JqPattern> patterns, JqTrackedValue value, JqScope scope)
    {
        JqScope unbound = JqPatterns.Unbound(patterns, scope);
        return JqPatterns.BindAlternatives(patterns, pattern => Bind(interpreter, pattern, value, unbound));
    }

    private static JqGenerator<JqTrackedBinding> Bind(JqInterpreter interpreter, JqPattern pattern, JqTrackedValue value, JqScope scope) => pattern switch
    {
        JqVariablePattern variable => new JqSingleOutput<JqTrackedBinding>(new(scope.WithVariable(variable.Name, value.Value), value)),
        JqArrayPattern array => new JqDeferredGenerator<JqTrackedBinding>(() => BindElements(interpreter, array.Elements, array.Elements.Count - 1, value, scope)),
        _ => BindMembers(interpreter, ((JqObjectPattern)pattern).Entries, 0, value, scope),
    };

    private static JqGenerator<JqTrackedBinding> BindElements(JqInterpreter interpreter, IReadOnlyList<JqPattern> elements, int index, JqTrackedValue value, JqScope scope)
    {
        if (index < 0)
        {
            return new JqSingleOutput<JqTrackedBinding>(new(scope, value));
        }

        JqTrackedValue element = JqPathEvaluator.Access(value, new JqNumber(index));
        return new JqFlatMap<JqTrackedBinding, JqTrackedBinding>(
            Bind(interpreter, elements[index], element, scope),
            bound => BindElements(interpreter, elements, index - 1, bound.Tracked.WithValue(value.Value), bound.Scope));
    }

    private static JqGenerator<JqTrackedBinding> BindMembers(JqInterpreter interpreter, IReadOnlyList<JqObjectPatternEntry> entries, int index, JqTrackedValue value, JqScope scope)
    {
        if (index == entries.Count)
        {
            return new JqSingleOutput<JqTrackedBinding>(new(scope, value));
        }

        JqObjectPatternEntry entry = entries[index];
        return new JqFlatMap<JqValue, JqTrackedBinding>(
            interpreter.Generate(entry.Key, value.Value, scope),
            key => new JqFlatMap<JqTrackedBinding, JqTrackedBinding>(
                BindMember(interpreter, entry, JqPathEvaluator.Access(value, key, interpreter.Cancellation), scope),
                bound => BindMembers(interpreter, entries, index + 1, bound.Tracked.WithValue(value.Value), bound.Scope)));
    }

    private static JqGenerator<JqTrackedBinding> BindMember(JqInterpreter interpreter, JqObjectPatternEntry entry, JqTrackedValue member, JqScope scope)
    {
        JqScope named = entry.Variable is null ? scope : scope.WithVariable(entry.Variable, member.Value);
        return entry.Value is null ? new JqSingleOutput<JqTrackedBinding>(new(named, member)) : Bind(interpreter, entry.Value, member, named);
    }
}
