using System.Collections;
using Snip.Miller.Records;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Makes Miller's values from decoded ones, as <c>mlrval_yaml.go</c> does: the nodes give each map's keys their order,
/// and keys the nodes do not name come last, sorted.
/// </summary>
/// <param name="limit">The limit on aliases.</param>
internal sealed class YamlRecordValueBuilder(YamlAliasLimit limit)
{
    /// <summary>How many maps and lists may hold one another: Snip's own limit, because the verbs and writers after the reader use the call stack for each level.</summary>
    internal const int MaximumDepth = 1000;

    private int depth;
    private MillerValue built = MillerValue.Null;

    /// <summary>Makes a document's value.</summary>
    /// <param name="value">The decoded value.</param>
    /// <param name="node">The node it was decoded from.</param>
    /// <returns>Miller's value.</returns>
    /// <exception cref="YamlException">The value is nested too deeply, or merges too many keys.</exception>
    public MillerValue Build(YamlValue value, YamlNode node)
    {
        NestedSteps.Run(this.Step(value, node));
        return this.built;
    }

    // A scalar is made at once; anything else gives the steps to run. Without a node, keys are sorted.
    private IEnumerator? Step(YamlValue value, YamlNode? node)
    {
        if (value is YamlScalarValue scalar)
        {
            this.built = scalar.Value;
            return null;
        }

        if (this.depth == MaximumDepth)
        {
            throw new YamlException($"yaml: snip data reads at most {MaximumDepth} levels of maps and lists");
        }

        this.depth++;
        YamlNode? target = node is YamlAliasNode alias ? alias.Target : node;
        return value is YamlMapValue map
            ? this.BuildMap(map, target as YamlMappingNode)
            : this.BuildArray(((YamlListValue)value).Items, target as YamlSequenceNode);
    }

    private IEnumerator BuildMap(YamlMapValue map, YamlMappingNode? node)
    {
        MillerMap fields = new();
        foreach ((string name, YamlNode valueNode) in node is null ? [] : YamlFieldOrder.Of(node, limit))
        {
            if (map.Entries.TryGetValue(name, out KeyValuePair<YamlScalarValue, YamlValue> entry))
            {
                yield return this.Step(entry.Value, valueNode);
                fields.Put(name, this.built);
            }
        }

        foreach (string name in UnnamedKeysOf(map, fields))
        {
            yield return this.Step(map.Entries[name].Value, null);
            fields.Put(name, this.built);
        }

        this.depth--;
        this.built = MillerValue.FromMap(fields);
    }

    private static string[] UnnamedKeysOf(YamlMapValue map, MillerMap fields)
    {
        string[] unnamed = fields.Count == map.Entries.Count ? [] : [.. map.Entries.Keys.Where(name => !fields.Contains(name))];
        Array.Sort(unnamed, YamlKeyOrder.CompareTexts);
        return unnamed;
    }

    private IEnumerator BuildArray(IReadOnlyList<YamlValue> items, YamlSequenceNode? node)
    {
        IReadOnlyList<YamlNode>? nodes = node?.Items.Count == items.Count ? node.Items : null;
        MillerValue[] elements = new MillerValue[items.Count];
        for (int index = 0; index < elements.Length; index++)
        {
            yield return this.Step(items[index], nodes?[index]);
            elements[index] = this.built;
        }

        this.depth--;
        this.built = MillerValue.FromArray(elements);
    }
}
