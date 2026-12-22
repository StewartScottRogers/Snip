namespace Snip.Bat.Themes.Engine;

/// <summary>Reads a <c>.tmTheme</c> file the way syntect's <c>Theme::parse_settings</c> does: the first <c>settings</c> entry is the global settings and each later entry a scoped item, an item syntect cannot read being skipped.</summary>
public static class ThemeReader
{
    /// <summary>Reads a theme.</summary>
    /// <param name="reader">The <c>.tmTheme</c> file's text.</param>
    /// <returns>The theme.</returns>
    /// <exception cref="ThemeReadException">The file is not XML, its root is not a dictionary, its <c>name</c> is not a string, its <c>settings</c> is not an array, or the array's first entry is not a dictionary of settings.</exception>
    public static Theme Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        Dictionary<string, object> root = PropertyListReader.Read(reader) as Dictionary<string, object>
            ?? throw new ThemeReadException("The theme's root is not a dictionary.");
        string? name = ReadName(root);
        List<object> entries = ReadEntries(root);
        List<ThemeItem> items = [];
        foreach (object entry in entries.Skip(1))
        {
            AddWhenReadable(items, entry);
        }

        return new Theme(name, ReadSettings((Dictionary<string, object>)entries[0], root), items);
    }

    private static string? ReadName(Dictionary<string, object> root)
    {
        if (!root.TryGetValue("name", out object? name))
        {
            return null;
        }

        return name as string ?? throw new ThemeReadException("The theme's name is not a string.");
    }

    private static List<object> ReadEntries(Dictionary<string, object> root)
    {
        if (root.GetValueOrDefault("settings") is not List<object> entries)
        {
            throw new ThemeReadException("The theme's settings is not an array.");
        }

        return entries.FirstOrDefault() is Dictionary<string, object>
            ? entries
            : throw new ThemeReadException("The theme's first settings entry is not a dictionary.");
    }

    private static ThemeSettings ReadSettings(Dictionary<string, object> first, Dictionary<string, object> root)
    {
        Dictionary<string, ThemeColour> colours = new(StringComparer.Ordinal);
        if (first.TryGetValue("settings", out object? settings))
        {
            AddColours(colours, settings as Dictionary<string, object> ?? throw new ThemeReadException("The theme's global settings is not a dictionary."));
        }

        AddGutterForeground(colours, root);
        return new ThemeSettings(colours);
    }

    // Some themes keep the gutter's colours apart from the global settings, which win over them.
    private static void AddGutterForeground(Dictionary<string, ThemeColour> colours, Dictionary<string, object> root)
    {
        if (root.GetValueOrDefault("gutterSettings") is Dictionary<string, object> gutter
            && gutter.GetValueOrDefault("foreground") is string text
            && ThemeColour.TryParse(text, out ThemeColour colour))
        {
            colours.TryAdd("gutterForeground", colour);
        }
    }

    private static void AddColours(Dictionary<string, ThemeColour> colours, Dictionary<string, object> values)
    {
        foreach ((string key, object value) in values)
        {
            if (value is string text && ThemeColour.TryParse(text, out ThemeColour colour))
            {
                colours[key] = colour;
            }
        }
    }

    private static void AddWhenReadable(List<ThemeItem> items, object entry)
    {
        if (entry is Dictionary<string, object> item
            && item.GetValueOrDefault("scope") is string selectors
            && item.GetValueOrDefault("settings") is Dictionary<string, object> values
            && ReadStyle(values) is StyleModifier style)
        {
            items.Add(new ThemeItem(ScopeSelectors.Parse(selectors), style));
        }
    }

    private static StyleModifier? ReadStyle(Dictionary<string, object> values)
    {
        bool read = TryReadFontStyle(values, out FontStyles? fontStyle)
            & TryReadColour(values, "foreground", out ThemeColour? foreground)
            & TryReadColour(values, "background", out ThemeColour? background);
        return read ? new StyleModifier(foreground, background, fontStyle) : null;
    }

    private static bool TryReadFontStyle(Dictionary<string, object> values, out FontStyles? setting)
    {
        setting = null;
        if (!values.TryGetValue("fontStyle", out object? value))
        {
            return true;
        }

        setting = value is string text && FontStylesParser.TryParse(text, out FontStyles parsed) ? parsed : null;
        return setting is not null;
    }

    private static bool TryReadColour(Dictionary<string, object> values, string name, out ThemeColour? setting)
    {
        setting = null;
        if (!values.TryGetValue(name, out object? value))
        {
            return true;
        }

        setting = value is string text && ThemeColour.TryParse(text, out ThemeColour parsed) ? parsed : null;
        return setting is not null;
    }
}
