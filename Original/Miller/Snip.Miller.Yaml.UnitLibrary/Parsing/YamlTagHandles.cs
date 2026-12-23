// Ported to C# from parserc.go of go.yaml.in/yaml/v3 v3.0.6 (MIT, Kirill Simonov and Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Nodes;
using Snip.Miller.Yaml.Scanning;

namespace Snip.Miller.Yaml.Parsing;

/// <summary>The handles that tags in the current document may start with, and the prefix each stands for.</summary>
internal sealed class YamlTagHandles
{
    private readonly Dictionary<string, string> prefixes = new(StringComparer.Ordinal);

    /// <summary>Forgets every handle.</summary>
    public void Clear() => this.prefixes.Clear();

    /// <summary>Adds the handle of a <c>%TAG</c> line.</summary>
    public void Add(YamlToken directive)
    {
        if (!this.prefixes.TryAdd(directive.Value, directive.Suffix))
        {
            throw YamlException.FromParser(default, directive.Start, "found duplicate %TAG directive");
        }
    }

    /// <summary>Adds the two handles every document has, unless a <c>%TAG</c> line gave them another prefix.</summary>
    public void AddDefaults()
    {
        this.prefixes.TryAdd("!", "!");
        this.prefixes.TryAdd("!!", "tag:yaml.org,2002:");
    }

    /// <summary>Gives the tag a token stands for, or null for <c>!</c> alone.</summary>
    /// <param name="token">The tag's token.</param>
    /// <param name="nodeStart">Where the tag's node starts.</param>
    public YamlTag? Resolve(YamlToken token, YamlMark nodeStart)
    {
        string? prefix = string.Empty;
        if (token.Value.Length > 0 && !this.prefixes.TryGetValue(token.Value, out prefix))
        {
            throw YamlException.FromParser(nodeStart, token.Start, "found undefined tag handle");
        }

        YamlTag tag = new(prefix, token.Suffix);
        return tag.IsNonSpecific ? null : tag;
    }
}
