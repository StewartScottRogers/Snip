using Snip.Bat.Syntax.Definitions;

namespace Snip.Bat.Syntax.Highlighting;

/// <summary>
/// A set of syntax definitions with every context reference resolved, as syntect's linked <c>SyntaxSet</c>: includes, pushes and sets
/// reach their contexts, within a syntax or across syntaxes by <c>scope:</c> or file name, an <c>embed</c> becomes a push of an escape
/// context and the embedded syntax, and each context that includes the prototype carries it. A reference to a syntax the
/// set does not hold reaches an empty context, so its text goes unmarked: Snip leaves out the syntaxes without a licence.
/// </summary>
public sealed class LinkedSyntaxSet
{
    private const string PrototypeName = "prototype";
    private const string MainName = "main";

    private readonly List<SyntaxDefinition> syntaxes;
    private readonly Dictionary<SyntaxContext, LinkedContext> linked = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SyntaxDefinition, HashSet<SyntaxContext>> withoutPrototype = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SyntaxDefinition, LinkedContext> outerMains = new(ReferenceEqualityComparer.Instance);
    private readonly Dictionary<SyntaxDefinition, LinkedContext> starts = new(ReferenceEqualityComparer.Instance);

    /// <summary>Initializes a new instance of the <see cref="LinkedSyntaxSet"/> class and links <paramref name="definitions"/>.</summary>
    /// <param name="definitions">The syntax definitions; a later one wins a <c>scope:</c> or file reference both answer.</param>
    public LinkedSyntaxSet(IEnumerable<SyntaxDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        syntaxes = [.. definitions];
        foreach (SyntaxDefinition syntax in syntaxes)
        {
            withoutPrototype[syntax] = PrototypeExclusions.Find(syntax);
        }

        foreach (SyntaxDefinition syntax in syntaxes)
        {
            starts[syntax] = LinkStart(syntax);
        }
    }

    /// <summary>Returns the context a parse of <paramref name="syntax"/> starts in.</summary>
    /// <param name="syntax">A syntax in this set.</param>
    /// <returns>syntect's <c>__start</c>: a context that pushes the syntax's outer main context.</returns>
    internal LinkedContext StartOf(SyntaxDefinition syntax) => starts[syntax];

    private LinkedContext LinkStart(SyntaxDefinition syntax)
    {
        LinkedContext start = new([], [], null);
        start.Entries.Add(new LinkedPattern(new SyntaxRegex(string.Empty), [], new Dictionary<int, IReadOnlyList<string>>(), new LinkedOperation(LinkedOperationKind.Push, 0, [OuterMainOf(syntax)]), null));
        return start;
    }

    private LinkedContext OuterMainOf(SyntaxDefinition syntax)
    {
        if (outerMains.TryGetValue(syntax, out LinkedContext? existing))
        {
            return existing;
        }

        LinkedContext outerMain = new([], [syntax.Scope], null);
        outerMains.Add(syntax, outerMain);
        if (syntax.Contexts.TryGetValue(MainName, out SyntaxContext? main))
        {
            outerMain.Prototype = main.MetaIncludePrototype ? PrototypeOf(syntax) : null;
            outerMain.Entries.Add(Link(syntax, main, includesPrototype: true));
        }

        return outerMain;
    }

    private LinkedContext? PrototypeOf(SyntaxDefinition syntax)
        => syntax.Contexts.TryGetValue(PrototypeName, out SyntaxContext? prototype) ? Link(syntax, prototype, includesPrototype: false) : null;

    private LinkedContext Link(SyntaxDefinition syntax, SyntaxContext context, bool includesPrototype)
    {
        if (linked.TryGetValue(context, out LinkedContext? existing))
        {
            return existing;
        }

        LinkedContext result = new(context.MetaScope, context.MetaContentScope, ClearOf(context));
        linked.Add(context, result);
        if (includesPrototype && context.MetaIncludePrototype && !withoutPrototype[syntax].Contains(context))
        {
            result.Prototype = PrototypeOf(syntax);
        }

        foreach (ContextPattern pattern in context.Patterns)
        {
            AddEntry(syntax, pattern, result.Entries);
        }

        return result;
    }

    private static ClearScopesOperation? ClearOf(SyntaxContext context)
    {
        if (context.ClearsAllScopes)
        {
            return new ClearScopesOperation(null);
        }

        return context.ClearScopes > 0 ? new ClearScopesOperation(context.ClearScopes) : null;
    }

    private void AddEntry(SyntaxDefinition syntax, ContextPattern pattern, List<ILinkedContextEntry> entries)
    {
        ILinkedContextEntry? entry = pattern is IncludePattern include ? Resolve(syntax, include.Context) : LinkMatch(syntax, (MatchPattern)pattern);
        if (entry is not null)
        {
            entries.Add(entry);
        }
    }

    private LinkedPattern LinkMatch(SyntaxDefinition syntax, MatchPattern pattern)
    {
        LinkedContext? withPrototype = pattern.WithPrototype is null ? null : Link(syntax, pattern.WithPrototype, includesPrototype: false);
        if (pattern.Operation is EmbedOperation embed)
        {
            return LinkEmbed(syntax, pattern, embed, withPrototype);
        }

        return new LinkedPattern(pattern.Regex, pattern.Scope, pattern.Captures, LinkOperation(syntax, pattern.Operation), withPrototype);
    }

    private LinkedPattern LinkEmbed(SyntaxDefinition syntax, MatchPattern pattern, EmbedOperation embed, LinkedContext? withPrototype)
    {
        LinkedContext escape = new([], embed.EmbedScope, null);
        escape.Entries.Add(new LinkedPattern(embed.Escape, [], embed.EscapeCaptures, LinkedOperation.PopOne, null));
        LinkedContext escapeAhead = new([], [], null);
        escapeAhead.Entries.Add(new LinkedPattern(new SyntaxRegex($"(?={embed.Escape.Source})"), [], new Dictionary<int, IReadOnlyList<string>>(), LinkedOperation.PopOne, null));
        LinkedOperation push = new(LinkedOperationKind.Push, 0, [escape, Resolve(syntax, embed.Context)]);
        return new LinkedPattern(pattern.Regex, pattern.Scope, pattern.Captures, push, withPrototype ?? escapeAhead);
    }

    private LinkedOperation LinkOperation(SyntaxDefinition syntax, MatchOperation? operation) => operation switch
    {
        PushOperation push => new LinkedOperation(LinkedOperationKind.Push, 0, [.. push.Contexts.Select(reference => Resolve(syntax, reference))]),
        SetOperation set => new LinkedOperation(LinkedOperationKind.Set, 0, [.. set.Contexts.Select(reference => Resolve(syntax, reference))]),
        PopOperation pop => new LinkedOperation(LinkedOperationKind.Pop, pop.Count, []),
        _ => LinkedOperation.None,
    };

    private LinkedContext? Resolve(SyntaxDefinition syntax, ContextReference reference) => reference switch
    {
        NamedContextReference named => ResolveNamed(syntax, named.Name),
        InlineContextReference inline => Link(syntax, inline.Context, includesPrototype: true),
        ScopeContextReference byScope => ResolveIn(syntaxes.LastOrDefault(candidate => candidate.Scope == byScope.Scope), byScope.SubContext),
        _ => ResolveByFile((FileContextReference)reference),
    };

    private LinkedContext? ResolveByFile(FileContextReference byFile)
        => ResolveIn(syntaxes.LastOrDefault(candidate => candidate.Name == byFile.Name), byFile.SubContext);

    private LinkedContext? ResolveNamed(SyntaxDefinition syntax, string name)
        => syntax.Contexts.TryGetValue(name, out SyntaxContext? context) ? Link(syntax, context, includesPrototype: true) : null;

    private LinkedContext? ResolveIn(SyntaxDefinition? target, string? subContext)
    {
        if (target is null)
        {
            return new LinkedContext([], [], null);
        }

        return subContext is null ? OuterMainOf(target) : ResolveNamed(target, subContext);
    }
}
