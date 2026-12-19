using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Destructuring: binds the variables of a <c>$name</c>, <c>[...]</c> or <c>{...}</c> pattern to the parts of a value,
/// once for each output of the object pattern's key expressions.
/// </summary>
internal static class JqPatterns
{
    /// <summary>Binds a pattern to a value, yielding one scope per binding; errors are raised as the bindings are enumerated.</summary>
    public static IEnumerable<JqScope> Bind(JqInterpreter interpreter, JqPattern pattern, JqValue value, JqScope scope)
    {
        foreach (JqScope bound in BindPattern(interpreter, pattern, value, scope))
        {
            yield return bound;
        }
    }

    /// <summary>
    /// Binds a pattern to a value as a generator: a <c>$name</c> pattern's one binding is known to be the last, so the
    /// body of <c>. as $x | body</c> runs in tail position.
    /// </summary>
    public static JqGenerator<JqScope> Binding(JqInterpreter interpreter, JqPattern pattern, JqValue value, JqScope scope)
    {
        return pattern is JqVariablePattern variable
            ? new JqSingleOutput<JqScope>(scope.WithVariable(variable.Name, value))
            : new JqEnumeratedOutputs<JqScope>(() => Bind(interpreter, pattern, value, scope));
    }

    private static IEnumerable<JqScope> BindPattern(JqInterpreter interpreter, JqPattern pattern, JqValue value, JqScope scope) => pattern switch
    {
        JqVariablePattern variable => [scope.WithVariable(variable.Name, value)],
        JqArrayPattern array => BindElements(interpreter, array.Elements, 0, value, scope),
        _ => BindMembers(interpreter, ((JqObjectPattern)pattern).Entries, 0, value, scope),
    };

    /// <summary>Binds the first of several <c>?//</c> patterns whose binding raises no error; the last one's error propagates.</summary>
    public static IEnumerable<JqScope> BindFirstMatching(JqInterpreter interpreter, IReadOnlyList<JqPattern> patterns, JqValue value, JqScope scope)
    {
        for (int index = 0; index < patterns.Count - 1; index++)
        {
            List<JqScope>? scopes = TryBindAll(interpreter, patterns[index], value, scope);
            if (scopes is not null)
            {
                return scopes;
            }
        }

        return Bind(interpreter, patterns[^1], value, scope);
    }

    /// <summary>Binds every variable any of the patterns names to <c>null</c>, as jq does before trying <c>?//</c> alternatives.</summary>
    public static JqScope WithNullVariables(IReadOnlyList<JqPattern> patterns, JqScope scope)
    {
        return patterns.SelectMany(Variables).Aggregate(scope, (bound, name) => bound.WithVariable(name, JqValue.Null));
    }

    private static List<JqScope>? TryBindAll(JqInterpreter interpreter, JqPattern pattern, JqValue value, JqScope scope)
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

    /// <summary>Gets the names of every variable a pattern binds.</summary>
    public static IEnumerable<string> Variables(JqPattern pattern) => pattern switch
    {
        JqVariablePattern variable => [variable.Name],
        JqArrayPattern array => array.Elements.SelectMany(Variables),
        _ => ((JqObjectPattern)pattern).Entries.SelectMany(EntryVariables),
    };

    private static IEnumerable<string> EntryVariables(JqObjectPatternEntry entry)
    {
        IEnumerable<string> own = entry.Variable is null ? [] : [entry.Variable];
        return entry.Value is null ? own : own.Concat(Variables(entry.Value));
    }

    private static IEnumerable<JqScope> BindElements(JqInterpreter interpreter, IReadOnlyList<JqPattern> elements, int index, JqValue value, JqScope scope)
    {
        if (index == elements.Count)
        {
            return [scope];
        }

        JqValue element = JqIndexing.Index(value, new JqNumber(index));
        return Bind(interpreter, elements[index], element, scope)
            .SelectMany(bound => BindElements(interpreter, elements, index + 1, value, bound));
    }

    private static IEnumerable<JqScope> BindMembers(JqInterpreter interpreter, IReadOnlyList<JqObjectPatternEntry> entries, int index, JqValue value, JqScope scope)
    {
        if (index == entries.Count)
        {
            return [scope];
        }

        JqObjectPatternEntry entry = entries[index];
        return interpreter.Evaluate(entry.Key, value, scope)
            .SelectMany(key => BindMember(interpreter, entry, JqIndexing.Index(value, key), scope))
            .SelectMany(bound => BindMembers(interpreter, entries, index + 1, value, bound));
    }

    private static IEnumerable<JqScope> BindMember(JqInterpreter interpreter, JqObjectPatternEntry entry, JqValue member, JqScope scope)
    {
        JqScope named = entry.Variable is null ? scope : scope.WithVariable(entry.Variable, member);
        return entry.Value is null ? [named] : Bind(interpreter, entry.Value, member, named);
    }
}
