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

    private static void Mark(SyntaxDefinition syntax, SyntaxContext prototype, HashSet<SyntaxContext> excluded)
    {
        Stack<SyntaxContext> unread = new([prototype]);
        while (unread.TryPop(out SyntaxContext? context))
        {
            if (!excluded.Add(context))
            {
                continue;
            }

            foreach (SyntaxContext target in context.Patterns.SelectMany(ReferencesOf).Select(reference => FindLocal(syntax, reference)).OfType<SyntaxContext>())
            {
                unread.Push(target);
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
