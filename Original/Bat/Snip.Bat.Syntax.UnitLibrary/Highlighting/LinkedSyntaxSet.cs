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
    private readonly Dictionary<SyntaxDefinition, LinkedContext> starts = new(ReferenceEqualityComparer.Instance);
    private readonly Queue<(SyntaxDefinition Syntax, SyntaxContext Context, LinkedContext Result)> unfilled = new();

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

        // A queue rather than calls inside calls: contexts may push each other in a chain of any length.
        while (unfilled.TryDequeue(out (SyntaxDefinition Syntax, SyntaxContext Context, LinkedContext Result) next))
        {
            foreach (ContextPattern pattern in next.Context.Patterns)
            {
                AddEntry(next.Syntax, pattern, next.Result.Entries);
            }
        }
    }

    /// <summary>Returns the context a parse of <paramref name="syntax"/> starts in.</summary>
    /// <param name="syntax">A syntax in this set.</param>
    /// <returns>syntect's <c>__start</c>: a context with the syntax's scope, which stays on the stack and pushes the syntax's outer main context.</returns>
    internal LinkedContext StartOf(SyntaxDefinition syntax) => starts[syntax];

    private LinkedContext LinkStart(SyntaxDefinition syntax)
    {
        LinkedContext start = new([], [syntax.Scope], null);
        start.Entries.Add(new LinkedPattern(new SyntaxRegex(string.Empty), [], new Dictionary<int, IReadOnlyList<string>>(), new LinkedOperation(LinkedOperationKind.Push, [LinkOuterMain(syntax)]), null));
        return start;
    }

    // syntect's __main: main without the syntax's scope, which the start context gives.
    private LinkedContext LinkOuterMain(SyntaxDefinition syntax)
    {
        if (!syntax.Contexts.TryGetValue(MainName, out SyntaxContext? main))
        {
            return new LinkedContext([], [], null);
        }

        LinkedContext outerMain = new(main.MetaScope, main.MetaContentScope, null) { Prototype = main.MetaIncludePrototype ? PrototypeOf(syntax) : null };
        outerMain.Entries.Add(Link(syntax, main, includesPrototype: true));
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

        LinkedContext result = new(context.MetaScope, MetaContentScopeOf(syntax, context), ClearOf(context));
        linked.Add(context, result);
        if (includesPrototype && context.MetaIncludePrototype && !withoutPrototype[syntax].Contains(context))
        {
            result.Prototype = PrototypeOf(syntax);
        }

        unfilled.Enqueue((syntax, context, result));
        return result;
    }

    // A push of main, from its own syntax or another, gives its text the syntax's scope.
    private static IReadOnlyList<string> MetaContentScopeOf(SyntaxDefinition syntax, SyntaxContext context)
        => ReferenceEquals(syntax.Contexts.GetValueOrDefault(MainName), context) ? [syntax.Scope, .. context.MetaContentScope] : context.MetaContentScope;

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
        escape.Entries.Add(new LinkedPattern(embed.Escape, [], embed.EscapeCaptures, LinkedOperation.Pop, null));
        LinkedContext escapeAhead = new([], [], null);
        escapeAhead.Entries.Add(new LinkedPattern(new SyntaxRegex($"(?={embed.Escape.Source})"), [], new Dictionary<int, IReadOnlyList<string>>(), LinkedOperation.Pop, null));
        LinkedOperation push = new(LinkedOperationKind.Push, [escape, Resolve(syntax, embed.Context)]);
        return new LinkedPattern(pattern.Regex, pattern.Scope, pattern.Captures, push, withPrototype ?? escapeAhead);
    }

    private LinkedOperation LinkOperation(SyntaxDefinition syntax, MatchOperation? operation) => operation switch
    {
        PushOperation push => new LinkedOperation(LinkedOperationKind.Push, [.. push.Contexts.Select(reference => Resolve(syntax, reference))]),
        SetOperation set => new LinkedOperation(LinkedOperationKind.Set, [.. set.Contexts.Select(reference => Resolve(syntax, reference))]),
        PopOperation => LinkedOperation.Pop,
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

        return ResolveNamed(target, subContext ?? MainName);
    }
}
