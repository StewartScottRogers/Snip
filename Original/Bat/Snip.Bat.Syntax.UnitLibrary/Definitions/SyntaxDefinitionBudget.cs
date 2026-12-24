namespace Snip.Bat.Syntax.Definitions;

/// <summary>Counts what loading one definition comes to, since YAML aliases and variables let a short file repeat itself without end.</summary>
internal sealed class SyntaxDefinitionBudget
{
    private int items;
    private long characters;

    /// <summary>Counts one item of a context, with the text of its values.</summary>
    /// <param name="item">The item.</param>
    /// <exception cref="SyntaxDefinitionException">The definition holds too many items or too much text.</exception>
    public void TakeItem(YamlNode item)
    {
        if (++items > SyntaxDefinitionLimits.MostContextItems)
        {
            throw new SyntaxDefinitionException(item.Line, $"the contexts hold more than {SyntaxDefinitionLimits.MostContextItems} items");
        }

        TakeCharacters(LengthOf(item, levels: 2), item.Line);
    }

    /// <summary>Counts one pattern, its variables written out.</summary>
    /// <param name="pattern">The pattern.</param>
    /// <param name="line">Its line, for errors.</param>
    /// <exception cref="SyntaxDefinitionException">The definition holds too much text, or the pattern nests too deeply.</exception>
    public void TakePattern(string pattern, int line)
    {
        TakeCharacters(pattern.Length, line);
        if (pattern.Length > SyntaxDefinitionLimits.DeepestPattern && OnigurumaPatternDepth.Of(pattern) > SyntaxDefinitionLimits.DeepestPattern)
        {
            throw new SyntaxDefinitionException(line, "the pattern's groups are nested too deeply");
        }
    }

    private void TakeCharacters(long count, int line)
    {
        characters += count;
        if (characters > SyntaxDefinitionLimits.MostCharacters)
        {
            throw new SyntaxDefinitionException(line, $"the values come to more than {SyntaxDefinitionLimits.MostCharacters} characters");
        }
    }

    // The item's own values and those of its captures. A context inside it has items of its own, which are counted when they are loaded.
    private static long LengthOf(YamlNode node, int levels)
    {
        if (node is YamlScalar scalar)
        {
            return 1 + scalar.Value.Length;
        }

        if (node is YamlSequence sequence)
        {
            return sequence.Items.Count;
        }

        long length = 1;
        foreach (KeyValuePair<string, YamlNode> entry in levels == 0 ? [] : ((YamlMapping)node).Entries)
        {
            length += entry.Key.Length + LengthOf(entry.Value, levels - 1);
        }

        return length;
    }
}
