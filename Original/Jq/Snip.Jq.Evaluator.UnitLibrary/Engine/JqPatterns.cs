using Snip.Jq.Json.Values;
using Snip.Jq.Parser.Syntax;

namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Destructuring: binds the variables of a <c>$name</c>, <c>[...]</c> or <c>{...}</c> pattern to the parts of a value,
/// once for each output of the object pattern's key expressions.
/// </summary>
internal static class JqPatterns
{
    /// <summary>
    /// Binds the first of one or more <c>?//</c> patterns to a value, giving one scope per binding, and the next
    /// pattern in its place on an error, whether the binding raised it or whatever consumes the scopes. With several
    /// patterns, every variable any of them names is <c>null</c> until bound.
    /// </summary>
    public static JqGenerator<JqScope> Bind(JqInterpreter interpreter, IReadOnlyList<JqPattern> patterns, JqValue value, JqScope scope)
    {
        JqScope unbound = Unbound(patterns, scope);
        return BindAlternatives(patterns, pattern => Bind(interpreter, pattern, value, unbound));
    }

    /// <summary>Runs a binding for the first pattern, and for the next one in its place on an error raised by it or downstream of it.</summary>
    /// <param name="patterns">The <c>?//</c> patterns; the last one's errors go on down.</param>
    /// <param name="bind">Makes the binding of a pattern.</param>
    /// <param name="index">The pattern to start with.</param>
    public static JqGenerator<TBinding> BindAlternatives<TBinding>(IReadOnlyList<JqPattern> patterns, Func<JqPattern, JqGenerator<TBinding>> bind, int index = 0)
    {
        JqGenerator<TBinding> bindings = bind(patterns[index]);
        return index == patterns.Count - 1
            ? bindings
            : new JqCatchingGenerator<TBinding>(bindings, _ => BindAlternatives(patterns, bind, index + 1), catchesDownstream: true);
    }

    /// <summary>
    /// Gets the scope patterns are bound in: with <c>?//</c> alternatives, every variable any of them names is bound to
    /// <c>null</c> first, as jq does.
    /// </summary>
    public static JqScope Unbound(IReadOnlyList<JqPattern> patterns, JqScope scope)
    {
        return patterns.Count == 1
            ? scope
            : patterns.SelectMany(pattern => Variables(pattern)).Aggregate(scope, (bound, name) => bound.WithVariable(name, JqValue.Null));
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

    // A $name pattern's one binding is known to be the last, so the body of `. as $x | body` runs in tail position.
    private static JqGenerator<JqScope> Bind(JqInterpreter interpreter, JqPattern pattern, JqValue value, JqScope scope) => pattern switch
    {
        JqVariablePattern variable => new JqSingleOutput<JqScope>(scope.WithVariable(variable.Name, value)),
        JqArrayPattern array => new JqDeferredGenerator<JqScope>(() => BindElements(interpreter, array.Elements, 0, value, scope)),
        _ => BindMembers(interpreter, ((JqObjectPattern)pattern).Entries, 0, value, scope),
    };

    private static JqGenerator<JqScope> BindElements(JqInterpreter interpreter, IReadOnlyList<JqPattern> elements, int index, JqValue value, JqScope scope)
    {
        if (index == elements.Count)
        {
            return new JqSingleOutput<JqScope>(scope);
        }

        JqValue element = JqIndexing.Index(value, new JqNumber(index));
        return new JqFlatMap<JqScope, JqScope>(
            Bind(interpreter, elements[index], element, scope),
            bound => BindElements(interpreter, elements, index + 1, value, bound));
    }

    private static JqGenerator<JqScope> BindMembers(JqInterpreter interpreter, IReadOnlyList<JqObjectPatternEntry> entries, int index, JqValue value, JqScope scope)
    {
        if (index == entries.Count)
        {
            return new JqSingleOutput<JqScope>(scope);
        }

        JqObjectPatternEntry entry = entries[index];
        return new JqFlatMap<JqValue, JqScope>(
            interpreter.Generate(entry.Key, value, scope),
            key => new JqFlatMap<JqScope, JqScope>(
                BindMember(interpreter, entry, JqIndexing.Index(value, key, interpreter.Cancellation), scope),
                bound => BindMembers(interpreter, entries, index + 1, value, bound)));
    }

    private static JqGenerator<JqScope> BindMember(JqInterpreter interpreter, JqObjectPatternEntry entry, JqValue member, JqScope scope)
    {
        JqScope named = entry.Variable is null ? scope : scope.WithVariable(entry.Variable, member);
        return entry.Value is null ? new JqSingleOutput<JqScope>(named) : Bind(interpreter, entry.Value, member, named);
    }
}
