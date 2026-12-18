namespace Snip.Gdu.Options;

/// <summary>A node of a config file read by <see cref="GduYamlReader"/>.</summary>
/// <param name="Line">The 1-based line the node starts on.</param>
internal abstract record GduYamlNode(int Line);

/// <summary>A scalar: plain, or quoted (which never resolves to a bool, an int or null).</summary>
/// <param name="Text">The scalar's text, unquoted and unescaped.</param>
/// <param name="Quoted">Whether it was single- or double-quoted.</param>
/// <param name="Line">The 1-based line.</param>
internal sealed record GduYamlScalar(string Text, bool Quoted, int Line) : GduYamlNode(Line)
{
    private static readonly string[] NullTexts = ["", "~", "null", "Null", "NULL"];

    /// <summary>Whether YAML resolves it to null: plain <c>~</c>, <c>null</c> or nothing.</summary>
    public bool IsNull => !Quoted && NullTexts.Contains(Text);
}

/// <summary>A sequence.</summary>
/// <param name="Items">The items, in order.</param>
/// <param name="Line">The 1-based line.</param>
internal sealed record GduYamlSequence(IReadOnlyList<GduYamlNode> Items, int Line) : GduYamlNode(Line);

/// <summary>A mapping.</summary>
/// <param name="Entries">The entries, in order, duplicates kept.</param>
/// <param name="Line">The 1-based line.</param>
internal sealed record GduYamlMapping(IReadOnlyList<GduYamlEntry> Entries, int Line) : GduYamlNode(Line);

/// <summary>One key and value of a mapping.</summary>
/// <param name="Key">The key's text.</param>
/// <param name="KeyLine">The 1-based line of the key.</param>
/// <param name="Value">The value.</param>
internal sealed record GduYamlEntry(string Key, int KeyLine, GduYamlNode Value);
