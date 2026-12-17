using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>Finds the contexts that never include their syntax's prototype because the prototype reaches them, as syntect's <c>recursively_mark_no_prototype</c>.</summary>
internal static class PrototypeExclusions
{
    /// <summary>Returns the prototype and every context of the same syntax it includes, pushes or sets, directly or through others.</summary>
    /// <param name="syntax">The syntax.</param>
    /// <returns>The contexts, compared by reference; empty when the syntax has no prototype.</returns>
    public static HashSet<SyntaxContext> Find(SyntaxDefinition syntax)
    {
        HashSet<SyntaxContext> excluded = new(ReferenceEqualityComparer.Instance);
        if (syntax.Contexts.TryGetValue("prototype", out SyntaxContext? prototype))
        {
            Mark(syntax, prototype, excluded);
        }

        return excluded;
    }

    private static void Mark(SyntaxDefinition syntax, SyntaxContext context, HashSet<SyntaxContext> excluded)
    {
        if (!excluded.Add(context))
        {
            return;
        }

        foreach (ContextReference reference in context.Patterns.SelectMany(ReferencesOf))
        {
            if (FindLocal(syntax, reference) is SyntaxContext target)
            {
                Mark(syntax, target, excluded);
            }
        }
    }

    private static IEnumerable<ContextReference> ReferencesOf(ContextPattern pattern) => pattern switch
    {
        IncludePattern include => [include.Context],
        MatchPattern { Operation: PushOperation push } => push.Contexts,
        MatchPattern { Operation: SetOperation set } => set.Contexts,
        _ => [],
    };

    private static SyntaxContext? FindLocal(SyntaxDefinition syntax, ContextReference reference) => reference switch
    {
        NamedContextReference named => syntax.Contexts.GetValueOrDefault(named.Name),
        InlineContextReference inline => inline.Context,
        _ => null,
    };
}
