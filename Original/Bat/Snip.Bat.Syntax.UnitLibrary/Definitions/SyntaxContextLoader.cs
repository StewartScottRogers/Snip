namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads one context of a syntax definition: its meta items, match items and include items, and
/// the contexts their push, set and embed name, as syntect's yaml_load does.</summary>
internal sealed class SyntaxContextLoader(SyntaxVariableResolver resolver)
{
    private const string SyntaxFileExtension = ".sublime-syntax";
    private const string ScopePrefix = "scope:";

    private readonly SyntaxDefinitionBudget budget = new();
    private int inlineDepth;

    public SyntaxContext LoadContext(YamlNode node)
    {
        if (++inlineDepth > SyntaxDefinitionLimits.DeepestInlineContext)
        {
            throw new SyntaxDefinitionException(node.Line, "the contexts are nested too deeply");
        }

        SyntaxContextBuilder builder = new();
        foreach (YamlNode item in YamlValues.RequireSequence(node, "a context").Items)
        {
            budget.TakeItem(item);
            LoadItem(YamlValues.RequireMapping(item, "a context item"), builder);
        }

        inlineDepth--;
        return builder.Build();
    }

    private void LoadItem(YamlMapping item, SyntaxContextBuilder builder)
    {
        if (builder.TryApplyMeta(item))
        {
            return;
        }

        if (item.Find("include") is YamlNode include)
        {
            builder.Patterns.Add(new IncludePattern(ParseReferenceName(YamlValues.RequireScalar(include, "'include'")), item.Line));
            return;
        }

        YamlNode match = item.Find("match")
            ?? throw new SyntaxDefinitionException(item.Line, "a context item needs 'match', 'include' or a meta key");
        builder.Patterns.Add(LoadMatch(item, match));
    }

    private MatchPattern LoadMatch(YamlMapping item, YamlNode match)
    {
        YamlNode? withPrototype = item.Find("with_prototype");
        SyntaxRegex regex = ReadRegex(match, "match");
        return new MatchPattern(
            regex,
            YamlValues.ReadScopes(item.Find("scope"), "scope"),
            ConsumingCaptureGroups.Keep(YamlValues.ReadCaptures(item.Find("captures"), "captures"), regex.Source),
            ReadOperation(item),
            withPrototype is null ? null : LoadContext(withPrototype),
            item.Line);
    }

    /// <summary>Reads a pattern, its variables substituted.</summary>
    /// <param name="node">The pattern as written.</param>
    /// <param name="key">The key it is the value of, for errors.</param>
    /// <returns>The pattern, not compiled yet.</returns>
    public SyntaxRegex ReadRegex(YamlNode node, string key)
    {
        string pattern = resolver.Resolve(YamlValues.RequireScalar(node, $"'{key}'"), node.Line);
        budget.TakePattern(pattern, node.Line);
        return new SyntaxRegex(pattern);
    }

    private MatchOperation? ReadOperation(YamlMapping item)
    {
        if (item.Find("pop") is not null)
        {
            return new PopOperation();
        }

        if (item.Find("push") is YamlNode push)
        {
            return new PushOperation(ReadReferences(push));
        }

        if (item.Find("set") is YamlNode set)
        {
            return new SetOperation(ReadReferences(set));
        }

        return item.Find("embed") is YamlNode embed ? ReadEmbed(item, embed) : null;
    }

    private EmbedOperation ReadEmbed(YamlMapping item, YamlNode embed)
    {
        YamlNode escape = item.Find("escape")
            ?? throw new SyntaxDefinitionException(item.Line, "'embed' needs an 'escape' pattern");
        SyntaxRegex escapeRegex = ReadRegex(escape, "escape");
        return new EmbedOperation(
            ReadReference(embed),
            YamlValues.ReadScopes(item.Find("embed_scope"), "embed_scope"),
            escapeRegex,
            ConsumingCaptureGroups.Keep(YamlValues.ReadCaptures(item.Find("escape_captures"), "escape_captures"), escapeRegex.Source));
    }

    private List<ContextReference> ReadReferences(YamlNode node)
    {
        if (node is YamlSequence sequence && IsReferenceList(sequence))
        {
            return [.. sequence.Items.Select(ReadReference)];
        }

        return [ReadReference(node)];
    }

    private static bool IsReferenceList(YamlSequence sequence)
        => sequence.Items.Count > 0
            && (sequence.Items[0] is YamlScalar || sequence.Items[0] is YamlSequence { Items: [YamlMapping, ..] });

    private ContextReference ReadReference(YamlNode node)
    {
        return node switch
        {
            YamlScalar scalar => ParseReferenceName(scalar.Value),
            YamlSequence => new InlineContextReference(LoadContext(node)),
            _ => throw new SyntaxDefinitionException(node.Line, "a context reference must be a name or a sequence of items"),
        };
    }

    private static ContextReference ParseReferenceName(string name)
    {
        int hash = name.IndexOf('#', StringComparison.Ordinal);
        string target = hash < 0 ? name : name[..hash];
        string? subContext = hash < 0 ? null : name[(hash + 1)..];
        if (target.StartsWith(ScopePrefix, StringComparison.Ordinal))
        {
            return new ScopeContextReference(target[ScopePrefix.Length..], subContext);
        }

        if (target.EndsWith(SyntaxFileExtension, StringComparison.Ordinal))
        {
            return new FileContextReference(target[(target.LastIndexOf('/') + 1)..^SyntaxFileExtension.Length], subContext);
        }

        return new NamedContextReference(name);
    }
}
