// Ported to C# from decode.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
using System.Globalization;
using System.Text;
using Snip.Miller.Formats.FixedWidth;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Collects the mistakes after which the YAML library decodes on, to report them together:
/// <c>yaml: unmarshal errors:</c> and a line for each.
/// </summary>
internal sealed class YamlUnmarshalErrors
{
    /// <summary>The length at which the report stops growing. A key repeated n times gives n²/2 lines, so a small text could otherwise fill the memory.</summary>
    internal const int MaximumLength = 1 << 24;

    private static readonly string[] CollectionTags = ["!!map", "!!seq"];

    private readonly StringBuilder lines = new();

    /// <summary>Reports every pair of equal keys in a mapping, as the library does: by the way they are written, a list or a map as an empty text.</summary>
    /// <param name="mapping">The mapping.</param>
    /// <returns><see langword="true"/> when a key is repeated.</returns>
    /// <exception cref="YamlException">The report is as long as it may get.</exception>
    public bool AddRepeatedKeys(YamlMappingNode mapping)
    {
        if (!HasRepeatedKeys(mapping))
        {
            return false;
        }

        Dictionary<(Type Kind, string Text), List<YamlNode>> keys = KeysByName(mapping);
        Dictionary<(Type Kind, string Text), int> places = [];
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Entries)
        {
            (Type Kind, string Text) name = NameOf(entry.Key);
            int place = places[name] = places.GetValueOrDefault(name) + 1;
            this.AddRepeats(entry.Key, name.Text, keys[name], place);
        }

        return true;
    }

    /// <summary>Reports a list or a map where the library wants text: a key of a mapping whose other keys are text.</summary>
    /// <param name="node">The list or map.</param>
    /// <exception cref="YamlException">The report is as long as it may get.</exception>
    public void AddCollectionForText(YamlCollectionNode node)
    {
        string tag = TagOf(node);
        string value = CollectionTags.Contains(tag) ? string.Empty : " ``";
        this.Add(string.Create(CultureInfo.InvariantCulture, $"line {node.Line}: cannot unmarshal {tag}{value} into string"));
    }

    /// <summary>Throws the report when it holds a mistake.</summary>
    /// <exception cref="YamlException">There was a mistake.</exception>
    public void ThrowIfAny()
    {
        if (this.lines.Length > 0)
        {
            throw this.Report();
        }
    }

    private static bool HasRepeatedKeys(YamlMappingNode mapping)
    {
        HashSet<(Type Kind, string Text)> names = [];
        return !mapping.Entries.All(entry => names.Add(NameOf(entry.Key)));
    }

    private static Dictionary<(Type Kind, string Text), List<YamlNode>> KeysByName(YamlMappingNode mapping) =>
        mapping.Entries.Select(entry => entry.Key).GroupBy(NameOf).ToDictionary(same => same.Key, same => same.ToList());

    private static string TagOf(YamlCollectionNode node) => node.Tag?.ToString() ?? CollectionTags[node is YamlMappingNode ? 0 : 1];

    private static (Type Kind, string Text) NameOf(YamlNode key) => (key.GetType(), key switch
    {
        YamlScalarNode scalar => scalar.Value,
        YamlAliasNode alias => alias.Name,
        _ => string.Empty,
    });

    private void AddRepeats(YamlNode first, string text, List<YamlNode> same, int start)
    {
        for (int index = start; index < same.Count; index++)
        {
            this.Add(string.Create(CultureInfo.InvariantCulture, $"line {same[index].Line}: mapping key {GoQuotedText.Quote(text)} already defined at line {first.Line}"));
        }
    }

    private void Add(string mistake)
    {
        this.lines.Append("\n  ").Append(mistake);
        if (this.lines.Length > MaximumLength)
        {
            throw this.Report();
        }
    }

    private YamlException Report() => new("yaml: unmarshal errors:" + this.lines.ToString());
}
