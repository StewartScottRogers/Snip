using System.Globalization;
using System.Text;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Yaml;

/// <summary>
/// Writes parsed YAML as <c>mlr --iyaml --ojsonl cat</c> does, for texts whose plain scalars are all strings or nulls:
/// a document is one line, or one line for each item when it is a sequence.
/// </summary>
internal static class YamlTreeText
{
    public static string JsonLinesOf(byte[] yaml)
    {
        List<string> lines = [];
        foreach (YamlNode document in DocumentsOf(yaml))
        {
            lines.AddRange(document is YamlSequenceNode records ? records.Items.Select(JsonOf) : [JsonOf(document)]);
        }

        return string.Join('\n', lines);
    }

    public static List<YamlNode> DocumentsOf(byte[] yaml)
    {
        YamlDocumentReader reader = new(new MemoryStream(yaml));
        List<YamlNode> documents = [];
        while (reader.ReadDocument() is { } document)
        {
            documents.Add(document);
        }

        return documents;
    }

    private static string JsonOf(YamlNode node) => node switch
    {
        YamlAliasNode alias => JsonOf(alias.Target),
        YamlSequenceNode sequence => $"[{string.Join(", ", sequence.Items.Select(JsonOf))}]",
        YamlMappingNode mapping => $"{{{string.Join(", ", mapping.Entries.Select(entry => $"{JsonOf(entry.Key)}: {JsonOf(entry.Value)}"))}}}",
        YamlScalarNode { Value: "", Style: YamlScalarStyle.Plain, Tag: null } => "null",
        YamlScalarNode scalar => Quoted(scalar.Value),
        _ => throw new InvalidOperationException(),
    };

    private static string Quoted(string value)
    {
        StringBuilder text = new("\"");
        foreach (char character in value)
        {
            text.Append(character switch
            {
                '"' => "\\\"",
                '\\' => @"\\",
                '\b' => "\\b",
                '\f' => "\\f",
                '\n' => "\\n",
                '\r' => "\\r",
                '\t' => "\\t",
                < ' ' => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}"),
                _ => character.ToString(),
            });
        }

        return text.Append('"').ToString();
    }
}
