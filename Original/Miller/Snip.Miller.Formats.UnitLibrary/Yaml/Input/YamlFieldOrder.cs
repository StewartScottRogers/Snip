using System.Collections;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Lists a mapping's field names in the order Miller gives them (<c>mlrval_yaml.go</c>): as they are written, with the
/// names of merged mappings where <c>&lt;&lt;</c> stands. A mapping's own key hides the same key of a mapping merged
/// into it, and an earlier merged mapping hides a later one.
/// </summary>
internal sealed class YamlFieldOrder
{
    private readonly YamlAliasLimit limit;
    private readonly List<KeyValuePair<string, YamlNode>> fields = [];
    private readonly HashSet<string> listed = new(StringComparer.Ordinal);

    // How many of the mappings being listed, one merged into the other, have the name as their own.
    private readonly Dictionary<string, int> owners = new(StringComparer.Ordinal);

    private YamlFieldOrder(YamlAliasLimit limit) => this.limit = limit;

    /// <summary>Lists a mapping's fields.</summary>
    /// <param name="mapping">The mapping.</param>
    /// <param name="limit">Counts the keys, since a merged mapping can be large and never have been decoded.</param>
    /// <returns>Each field's name and the node its value was written as.</returns>
    /// <exception cref="YamlException">There are far more keys than decoded nodes.</exception>
    public static IReadOnlyList<KeyValuePair<string, YamlNode>> Of(YamlMappingNode mapping, YamlAliasLimit limit)
    {
        YamlFieldOrder order = new(limit);
        NestedSteps.Run(order.List(mapping));
        return order.fields;
    }

    private static YamlNode TargetOf(YamlNode node) => node is YamlAliasNode alias ? alias.Target : node;

    private static IEnumerable<YamlMappingNode> SourcesOf(YamlNode merged) =>
        (TargetOf(merged) is YamlSequenceNode several ? several.Items : [merged]).Select(TargetOf).OfType<YamlMappingNode>();

    // A key that does not decode is named as written: a merged mapping that only gives an order was never decoded.
    private static string NameOf(YamlNode key)
    {
        if (TargetOf(key) is not YamlScalarNode scalar)
        {
            return string.Empty;
        }

        try
        {
            return YamlScalarResolver.Resolve(scalar).KeyText;
        }
        catch (YamlException)
        {
            return scalar.Value;
        }
    }

    private IEnumerator List(YamlMappingNode mapping)
    {
        Dictionary<string, YamlNode> own = this.OwnFieldsOf(mapping);
        this.CountOwners(own.Keys, 1);
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Entries)
        {
            if (YamlScalarResolver.IsMergeKey(entry.Key))
            {
                yield return this.ListMerged(entry.Value);
            }
            else
            {
                this.ListOwn(NameOf(entry.Key), own);
            }
        }

        this.CountOwners(own.Keys, -1);
    }

    private IEnumerator ListMerged(YamlNode merged)
    {
        foreach (YamlMappingNode source in SourcesOf(merged))
        {
            yield return this.List(source);
        }
    }

    private void ListOwn(string name, Dictionary<string, YamlNode> own)
    {
        if (this.owners[name] == 1 && this.listed.Add(name))
        {
            this.fields.Add(new(name, own[name]));
        }
    }

    private void CountOwners(IEnumerable<string> names, int change)
    {
        foreach (string name in names)
        {
            this.owners[name] = this.owners.GetValueOrDefault(name) + change;
        }
    }

    // Of two keys with the same name, such as 1 and 0x1, the later one's value counts.
    private Dictionary<string, YamlNode> OwnFieldsOf(YamlMappingNode mapping)
    {
        Dictionary<string, YamlNode> own = new(StringComparer.Ordinal);
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Entries)
        {
            this.limit.CountOrderedKey();
            if (!YamlScalarResolver.IsMergeKey(entry.Key))
            {
                own[NameOf(entry.Key)] = entry.Value;
            }
        }

        return own;
    }
}
