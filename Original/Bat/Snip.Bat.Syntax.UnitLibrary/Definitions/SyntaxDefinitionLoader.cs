namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads a .sublime-syntax file into a <see cref="SyntaxDefinition"/>, as syntect's yaml_load does:
/// <c>name</c>, <c>scope</c>, <c>file_extensions</c>, <c>first_line_match</c>, <c>hidden</c>, <c>variables</c>
/// and <c>contexts</c>, with every pattern's variables substituted.</summary>
public static class SyntaxDefinitionLoader
{
    /// <summary>Reads one syntax definition.</summary>
    /// <param name="text">The .sublime-syntax file's text.</param>
    /// <param name="fallbackName">The name the syntax takes when it has no <c>name</c> key: its file's name without extension.</param>
    /// <returns>The definition.</returns>
    /// <exception cref="SyntaxDefinitionException">The file is malformed; the message names the line.</exception>
    public static SyntaxDefinition Load(string text, string fallbackName)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(fallbackName);
        YamlMapping root = YamlValues.RequireMapping(YamlSubsetReader.Read(text), "a syntax definition");
        Dictionary<string, string> variables = ReadVariables(root.Find("variables"));
        SyntaxVariableResolver resolver = new(variables);
        YamlNode? firstLineMatch = root.Find("first_line_match");
        return new SyntaxDefinition(
            root.Find("name") is YamlNode name ? YamlValues.RequireScalar(name, "'name'") : fallbackName,
            YamlValues.RequireScalar(RequireKey(root, "scope"), "'scope'"),
            [.. ReadFileExtensions(root.Find("file_extensions"), "'file_extensions'"), .. ReadFileExtensions(root.Find("hidden_file_extensions"), "'hidden_file_extensions'")],
            firstLineMatch is null ? null : new SyntaxRegex(resolver.Resolve(YamlValues.RequireScalar(firstLineMatch, "'first_line_match'"), firstLineMatch.Line)),
            root.Find("hidden") is YamlNode hidden && YamlValues.ReadBoolean(hidden, "hidden"),
            variables,
            ReadContexts(RequireKey(root, "contexts"), new SyntaxContextLoader(resolver)));
    }

    private static YamlNode RequireKey(YamlMapping root, string key)
        => root.Find(key) ?? throw new SyntaxDefinitionException(root.Line, $"the syntax definition has no '{key}' key");

    private static Dictionary<string, string> ReadVariables(YamlNode? node)
    {
        Dictionary<string, string> variables = new(StringComparer.Ordinal);
        if (node is not null)
        {
            foreach (KeyValuePair<string, YamlNode> entry in YamlValues.RequireMapping(node, "'variables'").Entries)
            {
                variables[entry.Key] = YamlValues.RequireScalar(entry.Value, $"the variable '{entry.Key}'");
            }
        }

        return variables;
    }

    private static List<string> ReadFileExtensions(YamlNode? node, string key)
        => node is null
            ? []
            : [.. YamlValues.RequireSequence(node, key).Items.Select(item => YamlValues.RequireScalar(item, "a file extension"))];

    private static Dictionary<string, SyntaxContext> ReadContexts(YamlNode node, SyntaxContextLoader loader)
    {
        Dictionary<string, SyntaxContext> contexts = new(StringComparer.Ordinal);
        foreach (KeyValuePair<string, YamlNode> entry in YamlValues.RequireMapping(node, "'contexts'").Entries)
        {
            contexts[entry.Key] = loader.LoadContext(entry.Value);
        }

        if (!contexts.ContainsKey("main"))
        {
            throw new SyntaxDefinitionException(node.Line, "the contexts have no 'main' context");
        }

        return contexts;
    }
}
