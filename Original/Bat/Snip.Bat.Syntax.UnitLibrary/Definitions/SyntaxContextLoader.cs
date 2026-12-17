using System.Globalization;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads one context of a syntax definition: its meta items, match items and include items, and
/// the contexts their push, set and embed name, as syntect's yaml_load does.</summary>
internal sealed class SyntaxContextLoader(SyntaxVariableResolver resolver)
{
    private const string SyntaxFileExtension = ".sublime-syntax";
    private const string ScopePrefix = "scope:";

    public SyntaxContext LoadContext(YamlNode node)
    {
        SyntaxContextBuilder builder = new();
        foreach (YamlNode item in YamlValues.RequireSequence(node, "a context").Items)
        {
            LoadItem(YamlValues.RequireMapping(item, "a context item"), builder);
        }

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
        return new MatchPattern(
            ReadRegex(match, "match"),
            YamlValues.ReadScopes(item.Find("scope"), "scope"),
            YamlValues.ReadCaptures(item.Find("captures"), "captures"),
            ReadOperation(item),
            withPrototype is null ? null : LoadContext(withPrototype),
            item.Line);
    }

    private SyntaxRegex ReadRegex(YamlNode node, string key)
        => new(resolver.Resolve(YamlValues.RequireScalar(node, $"'{key}'"), node.Line));

    private MatchOperation? ReadOperation(YamlMapping item)
    {
        if (item.Find("pop") is YamlNode pop && ReadPop(pop) is PopOperation popOperation)
        {
            return popOperation;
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

    private static PopOperation? ReadPop(YamlNode node)
    {
        string text = YamlValues.RequireScalar(node, "'pop'");
        if (text == "false")
        {
            return null;
        }

        return new PopOperation(text == "true" ? 1 : ParsePopCount(text, node.Line));
    }

    private static int ParsePopCount(string text, int line)
    {
        if (int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count > 0)
        {
            return count;
        }

        throw new SyntaxDefinitionException(line, "'pop' must be true, false or a positive whole number");
    }

    private EmbedOperation ReadEmbed(YamlMapping item, YamlNode embed)
    {
        YamlNode escape = item.Find("escape")
            ?? throw new SyntaxDefinitionException(item.Line, "'embed' needs an 'escape' pattern");
        return new EmbedOperation(
            ReadReference(embed),
            YamlValues.ReadScopes(item.Find("embed_scope"), "embed_scope"),
            ReadRegex(escape, "escape"),
            YamlValues.ReadCaptures(item.Find("escape_captures"), "escape_captures"));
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
