namespace Snip.Bat.Syntax.Definitions;

/// <summary>A YAML mapping, block (<c>key: value</c> lines) or flow (<c>{a: b}</c>).</summary>
/// <param name="Entries">The entries in document order; keys are unique.</param>
/// <param name="Line">The one-based line the mapping starts on.</param>
public sealed record YamlMapping(IReadOnlyList<KeyValuePair<string, YamlNode>> Entries, int Line) : YamlNode(Line)
{
    /// <summary>Finds the value of a key.</summary>
    /// <param name="key">The key to look for.</param>
    /// <returns>The key's value, or <see langword="null"/> when the mapping has no such key.</returns>
    public YamlNode? Find(string key)
    {
        foreach (KeyValuePair<string, YamlNode> entry in Entries)
        {
            if (entry.Key == key)
            {
                return entry.Value;
            }
        }

        return null;
    }
}
