// Ported to C# from decode.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
using System.Collections;
using Snip.Miller.Yaml;
using Snip.Miller.Yaml.Nodes;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Decodes nodes into values as mlr's YAML library does: scalars by <see cref="YamlScalarResolver"/>, an alias as the
/// node it names, and <c>&lt;&lt;</c> as the keys of the mappings it lists that are not there yet. It counts every node
/// before it decodes it, so <see cref="YamlAliasLimit"/> stops a text whose aliases expand without end.
/// </summary>
/// <param name="limit">The limit on aliases.</param>
internal sealed class YamlNodeDecoder(YamlAliasLimit limit)
{
    private readonly HashSet<YamlAliasNode> openAliases = [];
    private YamlUnmarshalErrors errors = new();

    // The keys that mappings merged into the current one may not set, or null when nothing is being merged.
    private HashSet<string>? takenKeys;

    // What the last decoded node gave: null when the library leaves it out.
    private YamlValue? decoded;

    /// <summary>What the library decodes a node into.</summary>
    /// <param name="IsTextKey">Whether it is a key of a mapping whose keys are text.</param>
    /// <param name="MergedInto">The map a merged mapping's entries go into, or null.</param>
    private readonly record struct Target(bool IsTextKey, YamlMapValue? MergedInto = null);

    /// <summary>Decodes a document.</summary>
    /// <param name="document">The document's top node.</param>
    /// <returns>The value.</returns>
    /// <exception cref="YamlException">The library refuses the document.</exception>
    public YamlValue Decode(YamlNode document)
    {
        limit.StartDocument();
        this.errors = new();
        NestedSteps.Run(this.Decode(document, default));
        this.errors.ThrowIfAny();
        return this.decoded!;
    }

    private static YamlException NotMaps() => new("yaml: map merge requires map or sequence of maps as the value");

    private static string HashableText(YamlValue key) => key is YamlCollectionValue collection
        ? throw new YamlException("yaml: runtime error: hash of unhashable type " + collection.GoTypeName)
        : ((YamlScalarValue)key).KeyText;

    // A scalar is decoded at once; anything else gives the steps to run.
    private IEnumerator? Decode(YamlNode node, Target target)
    {
        YamlScalarNode? scalar = node as YamlScalarNode;
        limit.CountNode(this.openAliases.Count > 0, scalar?.Value.Length ?? 0);
        if (scalar is null)
        {
            return node is YamlAliasNode alias ? this.FollowAlias(alias, target) : this.DecodeCollection((YamlCollectionNode)node, target);
        }

        this.decoded = target.IsTextKey ? TextKeyOf(scalar) : YamlScalarResolver.Resolve(scalar);
        return null;
    }

    // A key merged into a mapping whose keys are text is taken as written, and a null one is left out.
    private static YamlScalarValue? TextKeyOf(YamlScalarNode scalar)
    {
        YamlScalarValue value = YamlScalarResolver.Resolve(scalar);
        return value.Kind switch
        {
            YamlScalarKind.Null => null,
            YamlScalarKind.Text => value,
            _ => YamlScalarValue.FromText(scalar.Value),
        };
    }

    private IEnumerator FollowAlias(YamlAliasNode alias, Target target)
    {
        if (!this.openAliases.Add(alias))
        {
            throw new YamlException($"yaml: anchor '{alias.Name}' value contains itself");
        }

        yield return this.Decode(alias.Target, target);
        this.openAliases.Remove(alias);
    }

    private IEnumerator? DecodeCollection(YamlCollectionNode node, Target target)
    {
        this.decoded = null;
        if (this.IsRefused(node, target.IsTextKey))
        {
            return null;
        }

        return node is YamlMappingNode mapping
            ? this.DecodeMapping(mapping, target.MergedInto ?? NewMapFor(mapping))
            : this.DecodeSequence((YamlSequenceNode)node);
    }

    private static YamlMapValue NewMapFor(YamlMappingNode mapping) => new(mapping.Entries.All(entry => YamlScalarResolver.HasTextTag(entry.Key)));

    private bool IsRefused(YamlCollectionNode node, bool isTextKey)
    {
        if (node is YamlMappingNode mapping && this.errors.AddRepeatedKeys(mapping))
        {
            return true;
        }

        if (isTextKey)
        {
            this.errors.AddCollectionForText(node);
        }

        return isTextKey;
    }

    private IEnumerator DecodeSequence(YamlSequenceNode node)
    {
        List<YamlValue> items = [];
        foreach (YamlNode item in node.Items)
        {
            yield return this.Decode(item, default);
            if (this.decoded is not null)
            {
                items.Add(this.decoded);
            }
        }

        this.decoded = new YamlListValue(items);
    }

    private IEnumerator DecodeMapping(YamlMappingNode node, YamlMapValue map)
    {
        HashSet<string>? taken = this.takenKeys;
        this.takenKeys = null;
        YamlNode? merged = null;
        foreach (KeyValuePair<YamlNode, YamlNode> entry in node.Entries)
        {
            if (YamlScalarResolver.IsMergeKey(entry.Key))
            {
                merged = entry.Value;
                continue;
            }

            yield return this.Decode(entry.Key, new Target(map.HasTextKeys));
            if (this.TakeKey(taken) is { } key)
            {
                yield return this.Decode(entry.Value, default);
                this.PutDecoded(map, key);
            }
        }

        this.takenKeys = taken;
        yield return merged is null ? null : this.Merge(node, merged, map);
        this.decoded = map;
    }

    // The key just decoded, or null when there is none or a mapping merged earlier has set it.
    private YamlScalarValue? TakeKey(HashSet<string>? taken)
    {
        if (this.decoded is null || taken?.Add(HashableText(this.decoded)) == false)
        {
            return null;
        }

        return this.decoded as YamlScalarValue ?? throw new YamlException("yaml: invalid map key: " + YamlGoSyntax.Write(this.decoded));
    }

    private void PutDecoded(YamlMapValue map, YamlScalarValue key)
    {
        if (this.decoded is not null)
        {
            map.Put(key, this.decoded);
        }
    }

    private IEnumerator Merge(YamlMappingNode parent, YamlNode merged, YamlMapValue map)
    {
        HashSet<string>? outerTaken = this.takenKeys;
        yield return outerTaken is null ? this.TakeKeysOf(parent) : null;
        foreach (YamlNode source in SourcesOf(merged))
        {
            yield return this.Decode(source, new Target(false, map));
        }

        this.takenKeys = outerTaken;
    }

    private IEnumerator TakeKeysOf(YamlMappingNode mapping)
    {
        HashSet<string> taken = new(StringComparer.Ordinal);
        foreach (KeyValuePair<YamlNode, YamlNode> entry in mapping.Entries)
        {
            yield return this.Decode(entry.Key, default);
            if (this.decoded is not null)
            {
                taken.Add(HashableText(this.decoded));
            }
        }

        this.takenKeys = taken;
    }

    // Checks each source only when it is reached, since a mistake in an earlier one is reported first.
    private static IEnumerable<YamlNode> SourcesOf(YamlNode merged) =>
        (merged is YamlSequenceNode several ? several.Items : [merged]).Select(source => IsMapping(source) ? source : throw NotMaps());

    private static bool IsMapping(YamlNode node) => (node is YamlAliasNode alias ? alias.Target : node) is YamlMappingNode;
}
