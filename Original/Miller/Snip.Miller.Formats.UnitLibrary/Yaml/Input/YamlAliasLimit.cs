// Ported to C# from decode.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
using Snip.Miller.Yaml;

namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>
/// Stops aliases from making a small text stand for a huge value. The share of a document's nodes that may be reached
/// through an alias is the YAML library's own. Two limits are Snip's, for work the library's does not count; each is
/// for the whole input and gives the library's message.
/// </summary>
internal sealed class YamlAliasLimit
{
    /// <summary>The most characters of scalars that may be decoded through aliases: Snip's own limit.</summary>
    internal const long MaximumAliasedCharacters = 1L << 30;

    /// <summary>How many more keys may be put in order than nodes were decoded: Snip's own limit.</summary>
    internal const long SpareOrderedKeys = 1L << 22;

    private const long LowNodeCount = 400_000;
    private const long HighNodeCount = 4_000_000;

    private long documentNodes;
    private long documentAliasedNodes;
    private long aliasedCharacters;
    private long keysLeft = SpareOrderedKeys;

    /// <summary>Starts counting a document's nodes; the library counts the document itself as one.</summary>
    public void StartDocument()
    {
        this.documentNodes = 1;
        this.documentAliasedNodes = 0;
    }

    /// <summary>Counts a node before it is decoded.</summary>
    /// <param name="isAliased">Whether an alias led to it.</param>
    /// <param name="characters">The length of a scalar's text, or 0.</param>
    /// <exception cref="YamlException">Aliases gave too much of the document.</exception>
    public void CountNode(bool isAliased, int characters)
    {
        this.documentNodes++;
        this.keysLeft++;
        if (isAliased)
        {
            this.documentAliasedNodes++;
            this.aliasedCharacters += characters;
        }

        ThrowIf(this.aliasedCharacters > MaximumAliasedCharacters
            || (this.documentAliasedNodes > 100 && this.documentNodes > 1000 && (double)this.documentAliasedNodes / this.documentNodes > AllowedShare(this.documentNodes)));
    }

    /// <summary>Counts a key before it is put in order. Each key put in order was counted as a node, save where two keys merged from one mapping have the same name.</summary>
    /// <exception cref="YamlException">Far more keys were put in order than nodes were decoded.</exception>
    public void CountOrderedKey() => ThrowIf(--this.keysLeft < 0);

    // 99% up to the low count, then evenly down to 10% at the high count.
    private static double AllowedShare(long nodes) =>
        0.99 - (0.89 * ((double)(Math.Clamp(nodes, LowNodeCount, HighNodeCount) - LowNodeCount) / (HighNodeCount - LowNodeCount)));

    private static void ThrowIf(bool isTooMuch)
    {
        if (isTooMuch)
        {
            throw new YamlException("yaml: document contains excessive aliasing");
        }
    }
}
