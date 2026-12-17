namespace Snip.Bat.Syntax.Definitions;

/// <summary>Collects a context's meta keys and patterns while its items are read.</summary>
internal sealed class SyntaxContextBuilder
{
    private IReadOnlyList<string> metaScope = [];
    private IReadOnlyList<string> metaContentScope = [];
    private bool metaIncludePrototype = true;
    private int clearScopes;
    private bool clearsAllScopes;

    public List<ContextPattern> Patterns { get; } = [];

    /// <summary>Applies an item's meta keys, if it has any.</summary>
    /// <returns>Whether the item had a meta key, so it is not a match or include item.</returns>
    public bool TryApplyMeta(YamlMapping item)
    {
        bool applied = false;
        foreach (KeyValuePair<string, YamlNode> entry in item.Entries)
        {
            applied |= TryApplyMetaKey(entry.Key, entry.Value);
        }

        return applied;
    }

    public SyntaxContext Build()
        => new(metaScope, metaContentScope, metaIncludePrototype, clearScopes, clearsAllScopes, Patterns);

    private bool TryApplyMetaKey(string key, YamlNode value)
    {
        switch (key)
        {
            case "meta_scope":
                metaScope = YamlValues.ReadScopes(value, key);
                return true;
            case "meta_content_scope":
                metaContentScope = YamlValues.ReadScopes(value, key);
                return true;
            case "meta_include_prototype":
                metaIncludePrototype = YamlValues.ReadBoolean(value, key);
                return true;
            case "clear_scopes":
                ApplyClearScopes(value);
                return true;
            default:
                return false;
        }
    }

    private void ApplyClearScopes(YamlNode value)
    {
        string text = YamlValues.RequireScalar(value, "'clear_scopes'");
        if (text == "true")
        {
            clearsAllScopes = true;
            return;
        }

        if (!int.TryParse(text, System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out clearScopes))
        {
            throw new SyntaxDefinitionException(value.Line, "'clear_scopes' must be true or a whole number");
        }
    }
}
