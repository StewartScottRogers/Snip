using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's check of a <c>--color</c> specification, its <c>parseTheme</c>.</summary>
internal static class FzfColorChecks
{
    private static readonly Regex SeparatorPattern = new("[\t\n\f\r ,]+", RegexOptions.CultureInvariant);

    private static readonly Regex HexColorPattern = new(@"^#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant);

    private static readonly FrozenSet<string> BaseSchemes = new[] { "dark", "light", "base16", "16", "bw", "no" }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Elements = new[]
    {
        "query", "input", "input-fg", "ghost", "disabled", "fg", "bg", "list-fg", "list-bg", "preview-fg", "preview-bg",
        "current-fg", "fg+", "current-bg", "bg+", "alt-bg", "selected-fg", "selected-bg", "nth", "nomatch", "gutter",
        "alt-gutter", "hl", "current-hl", "hl+", "selected-hl", "border", "preview-border", "separator", "scrollbar",
        "preview-scrollbar", "label", "list-label", "list-border", "preview-label", "prompt", "input-bg", "input-border",
        "input-label", "header-border", "header-label", "footer-border", "footer-label", "spinner", "info", "pointer",
        "marker", "header", "header-fg", "header-bg", "footer", "footer-fg", "footer-bg", "gap-line",
    }.ToFrozenSet(StringComparer.Ordinal);

    private static readonly FrozenSet<string> Attributes = new[]
    {
        string.Empty, "regular", "bold", "strong", "dim", "strip", "italic", "underline", "underline-double",
        "underline-curly", "underline-dotted", "underline-dashed", "blink", "reverse", "strikethrough", "black", "red",
        "green", "yellow", "blue", "magenta", "cyan", "white", "bright-black", "gray", "grey", "bright-red",
        "bright-green", "bright-yellow", "bright-blue", "bright-magenta", "bright-cyan", "bright-white",
    }.ToFrozenSet(StringComparer.Ordinal);

    /// <summary>Checks a colour specification and gives it back unchanged; as fzf does, the last bad entry is the one named.</summary>
    public static string? CheckColor(string? value)
    {
        string? invalid = Entries(value ?? string.Empty).LastOrDefault(entry => !IsValidEntry(entry));
        return invalid is null ? value : throw new FzfOptionsException($"invalid color specification: {invalid}");
    }

    private static IEnumerable<string> Entries(string value) =>
        SeparatorPattern.Split(value.ToLowerInvariant()).Select(entry => entry.Trim()).Where(entry => entry.Length > 0);

    private static bool IsValidEntry(string entry) => BaseSchemes.Contains(entry) || IsValidElement(entry.Split(':'));

    private static bool IsValidElement(string[] components) =>
        components.Length >= 2 && Elements.Contains(components[0]) && components.Skip(1).All(IsValidComponent);

    private static bool IsValidComponent(string component) =>
        Attributes.Contains(component) || HexColorPattern.IsMatch(component)
        || (int.TryParse(component, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int ansi) && ansi is >= -1 and <= 255);
}
