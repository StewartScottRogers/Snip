namespace Snip.Bat.Themes.Engine;

/// <summary>Builds <c>.tmTheme</c> text for the tests.</summary>
internal static class TestThemes
{
    /// <summary>The probe theme measured with bat 0.27.0 (the item list of the measurement recorded in BL-109).</summary>
    public static readonly string ProbeTheme = Plist(
        "<key>name</key><string>Sel</string><key>settings</key><array>"
        + "<dict><key>settings</key><dict><key>foreground</key><string>#102030</string><key>background</key><string>#000000</string></dict></dict>"
        + Item("keyword", Foreground("#110000"))
        + Item("keyword.control", Foreground("#220000"))
        + Item("meta keyword", Foreground("#330000"))
        + Item("string - meta", Foreground("#550000"))
        + Item("string", Foreground("#660000"))
        + Item("comment, constant", Foreground("#770000"))
        + Item("meta.block keyword.other", Foreground("#880000"))
        + Item("markup.bold", FontStyle("bold"))
        + Item("markup.italic", FontStyle("italic"))
        + Item("markup.underline", FontStyle("underline"))
        + Item("markup.both", Foreground("#990000") + FontStyle("bold italic underline"))
        + Item("ansi.red", Foreground("#01000000"))
        + Item("ansi.fixed", Foreground("#0c000000"))
        + Item("ansi.default", Foreground("#00000001"))
        + "</array>");

    /// <summary>Wraps dictionary content in a property list.</summary>
    /// <param name="content">The root dictionary's content.</param>
    /// <returns>The <c>.tmTheme</c> text.</returns>
    public static string Plist(string content) =>
        "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n"
        + $"<plist version=\"1.0\"><dict>{content}</dict></plist>";

    /// <summary>A scoped settings entry.</summary>
    /// <param name="scope">The scope setting.</param>
    /// <param name="settings">The settings dictionary's content.</param>
    /// <returns>The entry.</returns>
    public static string Item(string scope, string settings) =>
        $"<dict><key>scope</key><string>{scope}</string><key>settings</key><dict>{settings}</dict></dict>";

    /// <summary>A foreground setting.</summary>
    /// <param name="colour">The colour text.</param>
    /// <returns>The setting.</returns>
    public static string Foreground(string colour) => $"<key>foreground</key><string>{colour}</string>";

    /// <summary>A font style setting.</summary>
    /// <param name="styles">The style text.</param>
    /// <returns>The setting.</returns>
    public static string FontStyle(string styles) => $"<key>fontStyle</key><string>{styles}</string>";

    /// <summary>Reads theme text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The theme.</returns>
    public static Theme Read(string text)
    {
        using StringReader reader = new(text);
        return ThemeReader.Read(reader);
    }

    /// <summary>A scope stack from space-separated scope names.</summary>
    /// <param name="names">The names, outermost first.</param>
    /// <returns>The stack.</returns>
    public static Scope[] Stack(string names) => [.. names.Split(' ').Select(Scope.Parse)];
}
