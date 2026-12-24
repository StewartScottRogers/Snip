using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Cache;

/// <summary>Finds the contexts that syntaxes push or set and that no syntax has, in the words of syntect's <c>find_unlinked_contexts</c>.</summary>
internal static class UnresolvedReferences
{
    /// <summary>Describes them.</summary>
    /// <param name="checkedSyntaxes">The syntaxes whose references are followed.</param>
    /// <param name="syntaxes">Every syntax a reference may name.</param>
    /// <returns>One text per reference that leads nowhere, in ordinal order.</returns>
    public static IReadOnlyList<string> Describe(IReadOnlyList<SyntaxDefinition> checkedSyntaxes, IReadOnlyList<SyntaxDefinition> syntaxes) =>
        [.. checkedSyntaxes.SelectMany(syntax => ReferencesOf(syntax)
            .Where(reference => !IsResolved(reference, syntax, syntaxes))
            .Select(reference => $"Syntax '{syntax.Name}' with scope '{syntax.Scope}' has unresolved context reference {Describe(reference)}"))
            .Distinct(StringComparer.Ordinal)
            .Order(StringComparer.Ordinal)];

    private static IEnumerable<ContextReference> ReferencesOf(SyntaxDefinition syntax)
    {
        Stack<SyntaxContext> unread = new(syntax.Contexts.Values);
        while (unread.TryPop(out SyntaxContext? context))
        {
            foreach (MatchPattern pattern in context.Patterns.OfType<MatchPattern>())
            {
                if (pattern.WithPrototype is not null)
                {
                    unread.Push(pattern.WithPrototype);
                }

                foreach (ContextReference reference in ContextsOf(pattern.Operation))
                {
                    if (reference is InlineContextReference inline)
                    {
                        unread.Push(inline.Context);
                    }
                    else
                    {
                        yield return reference;
                    }
                }
            }
        }
    }

    private static IReadOnlyList<ContextReference> ContextsOf(MatchOperation? operation) => operation switch
    {
        PushOperation push => push.Contexts,
        SetOperation set => set.Contexts,
        _ => [],
    };

    private static bool IsResolved(ContextReference reference, SyntaxDefinition syntax, IReadOnlyList<SyntaxDefinition> syntaxes) => reference switch
    {
        NamedContextReference named => syntax.Contexts.ContainsKey(named.Name),
        ScopeContextReference byScope => Has(syntaxes.LastOrDefault(candidate => candidate.Scope == byScope.Scope), byScope.SubContext),
        _ => Has(syntaxes.LastOrDefault(candidate => candidate.Name == ((FileContextReference)reference).Name), ((FileContextReference)reference).SubContext),
    };

    private static bool Has(SyntaxDefinition? syntax, string? context) => syntax is not null && syntax.Contexts.ContainsKey(context ?? "main");

    private static string Describe(ContextReference reference) => reference switch
    {
        NamedContextReference named => $"Named({RustDebugText.Quote(named.Name)})",
        ScopeContextReference byScope => $"ByScope {{ scope: <{byScope.Scope}>, sub_context: {DescribeSubContext(byScope.SubContext)}, with_escape: false }}",
        _ => $"File {{ name: {RustDebugText.Quote(((FileContextReference)reference).Name)}, sub_context: {DescribeSubContext(((FileContextReference)reference).SubContext)}, with_escape: false }}",
    };

    private static string DescribeSubContext(string? name) => name is null ? "None" : $"Some({RustDebugText.Quote(name)})";
}
