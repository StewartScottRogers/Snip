using System.Globalization;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads typed values out of YAML nodes, failing with the node's line when a value has the wrong shape.</summary>
internal static class YamlValues
{
    private static readonly char[] ScopeSeparators = [' ', '\t', '\n'];

    public static YamlMapping RequireMapping(YamlNode node, string what)
        => node as YamlMapping ?? throw new SyntaxDefinitionException(node.Line, $"{what} must be a mapping");

    public static YamlSequence RequireSequence(YamlNode node, string what)
        => node as YamlSequence ?? throw new SyntaxDefinitionException(node.Line, $"{what} must be a sequence");

    public static string RequireScalar(YamlNode node, string what)
        => (node as YamlScalar)?.Value ?? throw new SyntaxDefinitionException(node.Line, $"{what} must be a string");

    public static bool ReadBoolean(YamlNode node, string key)
    {
        return RequireScalar(node, $"'{key}'") switch
        {
            "true" => true,
            "false" => false,
            _ => throw new SyntaxDefinitionException(node.Line, $"'{key}' must be true or false"),
        };
    }

    public static IReadOnlyList<string> ReadScopes(YamlNode? node, string key)
        => node is null ? [] : RequireScalar(node, $"'{key}'").Split(ScopeSeparators, StringSplitOptions.RemoveEmptyEntries);

    public static IReadOnlyDictionary<int, IReadOnlyList<string>> ReadCaptures(YamlNode? node, string key)
    {
        Dictionary<int, IReadOnlyList<string>> captures = [];
        if (node is not YamlMapping mapping)
        {
            // syntect reads captures only from a mapping and ignores any other value (Makefile's vpath rule).
            return captures;
        }

        foreach (KeyValuePair<string, YamlNode> entry in mapping.Entries)
        {
            if (!int.TryParse(entry.Key, NumberStyles.None, CultureInfo.InvariantCulture, out int group))
            {
                throw new SyntaxDefinitionException(entry.Value.Line, $"'{key}' has '{entry.Key}' where a capture group number belongs");
            }

            captures[group] = ReadScopes(entry.Value, key);
        }

        return captures;
    }
}
