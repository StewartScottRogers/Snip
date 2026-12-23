// Ported to C# from decode.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Licences/.
using Snip.Miller.Yaml.Nodes;
using Snip.Miller.Yaml.Parsing;
using Snip.Miller.Yaml.Scanning;

namespace Snip.Miller.Yaml;

/// <summary>
/// Reads a YAML stream one document at a time into nodes, as mlr 6.24.0's YAML library does, with its messages and its
/// depth limits. It decodes UTF-8, and UTF-16 with a byte order mark. After it throws, do not call it again.
/// </summary>
public sealed class YamlDocumentReader
{
    private readonly YamlEventParser events;

    // Anchors stay known in later documents, as in the library.
    private readonly Dictionary<string, YamlNode> anchors = new(StringComparer.Ordinal);
    private bool ended;

    /// <summary>Initializes a new instance of the <see cref="YamlDocumentReader"/> class.</summary>
    /// <param name="input">The bytes of the YAML text. The caller closes it.</param>
    public YamlDocumentReader(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        this.events = new YamlEventParser(new YamlScanner(new YamlCharacterInput(new YamlRawText(input))));
    }

    /// <summary>Reads the next document.</summary>
    /// <returns>The document's top node (an empty scalar for an empty document), or null after the last document.</returns>
    /// <exception cref="YamlException">The text is not YAML the library accepts.</exception>
    public YamlNode? ReadDocument()
    {
        this.ended = this.ended || this.events.Next().Kind == YamlEventKind.StreamEnd;
        return this.ended ? null : this.ReadTopNode();
    }

    // Open collections are kept in a list, not on the call stack: 10,000 levels of each kind may be nested.
    private YamlNode ReadTopNode()
    {
        YamlSequenceNode document = new(YamlCollectionStyle.Block) { Line = 1 };
        Stack<YamlCollectionNode> open = new();
        open.Push(document);
        for (YamlEvent next = this.events.Next(); next.Kind != YamlEventKind.DocumentEnd; next = this.events.Next())
        {
            if (next.Kind == YamlEventKind.CollectionEnd)
            {
                open.Pop();
                continue;
            }

            YamlNode node = this.NodeOf(next);
            open.Peek().Add(node);
            if (node is YamlCollectionNode collection)
            {
                open.Push(collection);
            }
        }

        return document.Items[0];
    }

    private YamlNode NodeOf(YamlEvent start)
    {
        if (start.Kind == YamlEventKind.Alias)
        {
            return this.AliasOf(start);
        }

        YamlNode node = start.Kind == YamlEventKind.Scalar
            ? new YamlScalarNode(start.Value, start.ScalarStyle) { Line = start.Line, Tag = start.Tag, Anchor = start.Anchor }
            : CollectionOf(start);
        if (node.Anchor is not null)
        {
            this.anchors[node.Anchor] = node;
        }

        return node;
    }

    private static YamlCollectionNode CollectionOf(YamlEvent start) => start.Kind == YamlEventKind.SequenceStart
        ? new YamlSequenceNode(start.CollectionStyle) { Line = start.Line, Tag = start.Tag, Anchor = start.Anchor }
        : new YamlMappingNode(start.CollectionStyle) { Line = start.Line, Tag = start.Tag, Anchor = start.Anchor };

    private YamlAliasNode AliasOf(YamlEvent alias) => this.anchors.TryGetValue(alias.Value, out YamlNode? target)
        ? new YamlAliasNode(alias.Value, target) { Line = alias.Line }
        : throw YamlException.WithoutLine($"unknown anchor '{alias.Value}' referenced");
}
