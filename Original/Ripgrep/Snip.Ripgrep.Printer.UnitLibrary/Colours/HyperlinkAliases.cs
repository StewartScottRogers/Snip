namespace Snip.Ripgrep.Printer.Colours;

/// <summary>rg 16.0.0's <c>--hyperlink-format</c> aliases and the formats they stand for.</summary>
public static class HyperlinkAliases
{
    private static readonly Dictionary<string, string> Formats = new(StringComparer.Ordinal)
    {
        ["none"] = string.Empty,
        ["cursor"] = "cursor://file{path}:{line}:{column}",
        ["file"] = "file://{host}{path}",
        ["grep+"] = "grep+://{path}:{line}",
        ["kitty"] = "file://{host}{path}#{line}",
        ["macvim"] = "mvim://open?url=file://{path}&line={line}&column={column}",
        ["textmate"] = "txmt://open?url=file://{path}&line={line}&column={column}",
        ["vscode"] = "vscode://file{path}:{line}:{column}",
        ["vscode-insiders"] = "vscode-insiders://file{path}:{line}:{column}",
        ["vscodium"] = "vscodium://file{path}:{line}:{column}",
        ["zed"] = "zed://file{path}:{line}:{column}",
    };

    /// <summary>The aliases in the order rg lists them.</summary>
    public static IReadOnlyList<string> Names { get; } =
        ["default", "none", "cursor", "file", "grep+", "kitty", "macvim", "textmate", "vscode", "vscode-insiders", "vscodium", "zed"];

    /// <summary>
    /// The format an alias stands for, or the text itself when it is not an alias. <c>default</c> is <c>file://{path}</c>
    /// on Windows and <c>file://{host}{path}</c> elsewhere; <c>none</c> is the empty format.
    /// </summary>
    /// <param name="text">The <c>--hyperlink-format</c> value.</param>
    /// <param name="isWindows">Whether the process runs on Windows.</param>
    /// <returns>The format.</returns>
    public static string Resolve(string text, bool isWindows)
    {
        if (text == "default")
        {
            return isWindows ? "file://{path}" : "file://{host}{path}";
        }

        return Formats.TryGetValue(text, out string? format) ? format : text;
    }
}
