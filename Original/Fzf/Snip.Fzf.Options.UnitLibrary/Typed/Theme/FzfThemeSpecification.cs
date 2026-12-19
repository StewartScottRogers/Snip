using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using A = Snip.Fzf.Options.Typed.Theme.FzfTextAttributes;
using E = Snip.Fzf.Options.Typed.Theme.FzfThemeElement;

namespace Snip.Fzf.Options.Typed.Theme;

/// <summary>fzf 0.76.0's <c>parseTheme</c>: applies one <c>--color</c> specification to a theme.</summary>
internal static class FzfThemeSpecification
{
    private static readonly Regex SeparatorPattern = new("[\t\n\f\r ,]+", RegexOptions.CultureInvariant);

    private static readonly Regex HexColorPattern = new(@"^#[0-9a-fA-F]{6}\z", RegexOptions.CultureInvariant);

    private static readonly FrozenDictionary<string, FzfColorTheme> BaseSchemes = new Dictionary<string, FzfColorTheme>
    {
        ["dark"] = FzfColorTheme.Dark256,
        ["light"] = FzfColorTheme.Light256,
        ["base16"] = FzfColorTheme.Default16,
        ["16"] = FzfColorTheme.Default16,
        ["bw"] = FzfColorTheme.NoColor,
        ["no"] = FzfColorTheme.NoColor,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, FzfThemeElement> Elements = new Dictionary<string, FzfThemeElement>
    {
        ["query"] = E.Input,
        ["input"] = E.Input,
        ["input-fg"] = E.Input,
        ["ghost"] = E.Ghost,
        ["disabled"] = E.Disabled,
        ["fg"] = E.Fg,
        ["bg"] = E.Bg,
        ["list-fg"] = E.ListFg,
        ["list-bg"] = E.ListBg,
        ["preview-fg"] = E.PreviewFg,
        ["preview-bg"] = E.PreviewBg,
        ["current-fg"] = E.CurrentFg,
        ["fg+"] = E.CurrentFg,
        ["current-bg"] = E.CurrentBg,
        ["bg+"] = E.CurrentBg,
        ["alt-bg"] = E.AltBg,
        ["selected-fg"] = E.SelectedFg,
        ["selected-bg"] = E.SelectedBg,
        ["nth"] = E.Nth,
        ["nomatch"] = E.Nomatch,
        ["gutter"] = E.Gutter,
        ["alt-gutter"] = E.AltGutter,
        ["hl"] = E.Highlight,
        ["current-hl"] = E.CurrentHighlight,
        ["hl+"] = E.CurrentHighlight,
        ["selected-hl"] = E.SelectedHighlight,
        ["border"] = E.Border,
        ["preview-border"] = E.PreviewBorder,
        ["separator"] = E.Separator,
        ["scrollbar"] = E.Scrollbar,
        ["preview-scrollbar"] = E.PreviewScrollbar,
        ["label"] = E.Label,
        ["list-label"] = E.ListLabel,
        ["list-border"] = E.ListBorder,
        ["preview-label"] = E.PreviewLabel,
        ["prompt"] = E.Prompt,
        ["input-bg"] = E.InputBg,
        ["input-border"] = E.InputBorder,
        ["input-label"] = E.InputLabel,
        ["header-border"] = E.HeaderBorder,
        ["header-label"] = E.HeaderLabel,
        ["footer-border"] = E.FooterBorder,
        ["footer-label"] = E.FooterLabel,
        ["spinner"] = E.Spinner,
        ["info"] = E.Info,
        ["pointer"] = E.Pointer,
        ["marker"] = E.Marker,
        ["header"] = E.Header,
        ["header-fg"] = E.Header,
        ["header-bg"] = E.HeaderBg,
        ["footer"] = E.Footer,
        ["footer-fg"] = E.Footer,
        ["footer-bg"] = E.FooterBg,
        ["gap-line"] = E.GapLine,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, A> AddedAttributes = new Dictionary<string, A>
    {
        ["bold"] = A.Bold,
        ["strong"] = A.Bold,
        ["dim"] = A.Dim,
        ["strip"] = A.Strip,
        ["italic"] = A.Italic,
        ["underline"] = A.Underline,
        ["underline-double"] = A.Underline | A.UnderlineDouble,
        ["underline-curly"] = A.Underline | A.UnderlineCurly,
        ["underline-dotted"] = A.Underline | A.UnderlineDotted,
        ["underline-dashed"] = A.Underline | A.UnderlineDashed,
        ["blink"] = A.Blink,
        ["reverse"] = A.Reverse,
        ["strikethrough"] = A.StrikeThrough,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, int> NamedColors = new Dictionary<string, int>
    {
        ["black"] = 0,
        ["red"] = 1,
        ["green"] = 2,
        ["yellow"] = 3,
        ["blue"] = 4,
        ["magenta"] = 5,
        ["cyan"] = 6,
        ["white"] = 7,
        ["bright-black"] = 8,
        ["gray"] = 8,
        ["grey"] = 8,
        ["bright-red"] = 9,
        ["bright-green"] = 10,
        ["bright-yellow"] = 11,
        ["bright-blue"] = 12,
        ["bright-magenta"] = 13,
        ["bright-cyan"] = 14,
        ["bright-white"] = 15,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// Applies <paramref name="specification"/> to <paramref name="theme"/>, ignoring case: a base scheme replaces
    /// the theme and becomes the base theme; <c>ELEMENT:COLOR:ATTRIBUTE...</c> merges onto one element. As fzf
    /// does, the last bad entry is the one named.
    /// </summary>
    /// <returns>The base theme the specification names (<see langword="null"/> when it names none) and the new theme.</returns>
    public static (FzfColorTheme? BaseTheme, FzfColorTheme Theme) Apply(FzfColorTheme theme, string specification)
    {
        FzfColorTheme? baseTheme = null;
        string? invalid = null;
        foreach (string entry in Entries(specification))
        {
            if (BaseSchemes.TryGetValue(entry, out FzfColorTheme? scheme))
            {
                (baseTheme, theme) = (scheme, scheme);
                continue;
            }

            FzfColorTheme? merged = MergeElement(theme, entry);
            invalid = merged is null ? entry : invalid;
            theme = merged ?? theme;
        }

        return invalid is null ? (baseTheme, theme) : throw new FzfOptionsException($"invalid color specification: {invalid}");
    }

    private static IEnumerable<string> Entries(string value) =>
        SeparatorPattern.Split(value.ToLowerInvariant()).Select(entry => entry.Trim()).Where(entry => entry.Length > 0);

    private static FzfColorTheme? MergeElement(FzfColorTheme theme, string entry)
    {
        string[] components = entry.Split(':');
        if (components.Length < 2 || !Elements.TryGetValue(components[0], out FzfThemeElement element))
        {
            return null;
        }

        FzfColorAttribute? attribute = theme[element];
        foreach (string component in components.Skip(1))
        {
            attribute = attribute is null ? null : MergeComponent(attribute.Value, component);
        }

        return attribute is null ? null : theme.With(element, attribute.Value);
    }

    private static FzfColorAttribute? MergeComponent(FzfColorAttribute attribute, string component)
    {
        if (AddedAttributes.TryGetValue(component, out A added))
        {
            return attribute with { Attributes = attribute.Attributes | added };
        }

        if (NamedColors.TryGetValue(component, out int named))
        {
            return attribute with { Color = FzfColor.Ansi(named) };
        }

        return component switch
        {
            "regular" => attribute with { Attributes = A.Regular },
            "" => attribute,
            _ => ParseColor(component) is FzfColor color ? attribute with { Color = color } : null,
        };
    }

    private static FzfColor? ParseColor(string component)
    {
        if (HexColorPattern.IsMatch(component))
        {
            return FzfColor.Rgb(int.Parse(component.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture));
        }

        return int.TryParse(component, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int ansi) ? AnsiOrDefault(ansi) : null;
    }

    private static FzfColor? AnsiOrDefault(int ansi) => ansi switch
    {
        -1 => FzfColor.Default,
        >= 0 and <= 255 => FzfColor.Ansi(ansi),
        _ => null,
    };
}
