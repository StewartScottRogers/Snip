using System.Collections.Frozen;

namespace Snip.Fzf.Options.Typed.Border;

/// <summary>
/// fzf 0.76.0's border style for each section after its options (<c>Options.BorderShape</c>,
/// <c>ListBorderShape</c>, <c>InputBorderShape</c>, <c>HeaderBorderShape</c>, <c>HeaderLinesShape</c> and
/// <c>FooterBorderShape</c>), before the finder gives an <see cref="FzfBorderStyle.Undefined"/> section its default.
/// The preview's border belongs to the preview window.
/// </summary>
/// <param name="Default">The style a border option given without a style takes: the platform's, or the one <c>--style full:STYLE</c> named.</param>
/// <param name="Border">The border around fzf (<c>--border</c>).</param>
/// <param name="List">The list section's border (<c>--list-border</c>).</param>
/// <param name="Input">The input section's border (<c>--input-border</c>).</param>
/// <param name="Header">The header section's border (<c>--header-border</c>).</param>
/// <param name="HeaderLines">The header lines' border (<c>--header-lines-border</c>).</param>
/// <param name="Footer">The footer section's border (<c>--footer-border</c>).</param>
public sealed record FzfBorderStyles(
    FzfBorderStyle Default,
    FzfBorderStyle Border,
    FzfBorderStyle List,
    FzfBorderStyle Input,
    FzfBorderStyle Header,
    FzfBorderStyle HeaderLines,
    FzfBorderStyle Footer)
{
    /// <summary>The style fzf 0.76.0's Windows build gives a border option without a style (<c>tui.DefaultBorderShape</c>).</summary>
    public const FzfBorderStyle WindowsDefault = FzfBorderStyle.Sharp;

    /// <summary>The style fzf 0.76.0's Linux and macOS builds give a border option without a style.</summary>
    public const FzfBorderStyle UnixDefault = FzfBorderStyle.Rounded;

    private static readonly FrozenDictionary<string, Func<FzfBorderStyles, string?, FzfBorderStyles>> Effects =
        new Dictionary<string, Func<FzfBorderStyles, string?, FzfBorderStyles>>
        {
            ["border"] = (s, v) => s with { Border = s.Named(v) },
            ["list-border"] = (s, v) => s with { List = s.NamedListStyle(v) },
            ["input-border"] = (s, v) => s with { Input = s.Named(v) },
            ["header-border"] = (s, v) => s with { Header = s.Named(v) },
            ["header-lines-border"] = (s, v) => s with { HeaderLines = s.Named(v) },
            ["footer-border"] = (s, v) => s with { Footer = s.Named(v) },
            ["no-border"] = (s, _) => s with { Border = FzfBorderStyle.None },
            ["no-list-border"] = (s, _) => s with { List = FzfBorderStyle.None },
            ["no-input-border"] = (s, _) => s with { Input = FzfBorderStyle.None },
            ["no-header-border"] = (s, _) => s with { Header = FzfBorderStyle.None },
            ["no-header-lines-border"] = (s, _) => s with { HeaderLines = FzfBorderStyle.Undefined },
            ["no-footer-border"] = (s, _) => s with { Footer = FzfBorderStyle.None },
        }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>
    /// The border styles the options leave, as fzf 0.76.0 builds them: each option in
    /// <see cref="FzfOptions.InteractiveOrder"/> applies in turn. A border option sets its section (without a style,
    /// to <see cref="Default"/>; <c>--list-border</c> takes <see cref="FzfBorderStyle.Rounded"/> where that is
    /// <see cref="FzfBorderStyle.Line"/>), its <c>--no-</c> form clears it, and <c>--style</c> applies its preset.
    /// </summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="platformDefault">The platform's default style: <see cref="WindowsDefault"/> on Windows, otherwise <see cref="UnixDefault"/>.</param>
    /// <returns>The border styles.</returns>
    public static FzfBorderStyles From(FzfOptions options, FzfBorderStyle platformDefault)
    {
        ArgumentNullException.ThrowIfNull(options);
        FzfBorderStyles start = new(
            platformDefault, FzfBorderStyle.Undefined, FzfBorderStyle.Undefined, FzfBorderStyle.Undefined,
            FzfBorderStyle.Undefined, FzfBorderStyle.Undefined, FzfBorderStyle.Undefined);
        return options.InteractiveOrder.Aggregate(start, (styles, option) => styles.Apply(option.Key, option.Value, platformDefault));
    }

    private FzfBorderStyles Apply(string name, string? value, FzfBorderStyle platformDefault)
    {
        if (name == "style")
        {
            return WithPreset(value!, platformDefault);
        }

        return Effects.TryGetValue(name, out Func<FzfBorderStyles, string?, FzfBorderStyles>? effect) ? effect(this, value) : this;
    }

    private FzfBorderStyle Named(string? name) => name is null ? Default : FzfBorderStyleNames.Parse(name);

    private FzfBorderStyle NamedListStyle(string? name) => Named(name) is FzfBorderStyle.Line ? FzfBorderStyle.Rounded : Named(name);

    /// <summary>fzf's <c>applyPreset</c>, for the border styles: <c>default</c>, <c>minimal</c> or <c>full[:STYLE]</c>.</summary>
    private FzfBorderStyles WithPreset(string preset, FzfBorderStyle platformDefault) => preset.ToLowerInvariant() switch
    {
        "default" => this with { Default = platformDefault, List = FzfBorderStyle.Undefined, Input = FzfBorderStyle.Undefined, Header = FzfBorderStyle.Undefined, Footer = FzfBorderStyle.Undefined },
        "minimal" => this with { Default = platformDefault, List = FzfBorderStyle.Undefined, Input = FzfBorderStyle.Undefined, Header = FzfBorderStyle.Undefined, Footer = FzfBorderStyle.Line },
        _ => WithFullPreset(FullPresetStyle(preset, platformDefault)),
    };

    /// <summary>The style <c>--style full[:STYLE]</c> makes the default: <c>STYLE</c>, or the platform's when none is named.</summary>
    internal static FzfBorderStyle FullPresetStyle(string preset, FzfBorderStyle platformDefault)
    {
        string[] tokens = preset.Split(':', 2);
        return tokens.Length == 2 && tokens[1].Length > 0 ? FzfBorderStyleNames.Parse(tokens[1]) : platformDefault;
    }

    private FzfBorderStyles WithFullPreset(FzfBorderStyle style) => this with
    {
        Default = style,
        List = style == FzfBorderStyle.Line ? List : style,
        Input = style,
        Header = style,
        Footer = style,
        Border = style == FzfBorderStyle.Line ? style : Border,
    };
}
