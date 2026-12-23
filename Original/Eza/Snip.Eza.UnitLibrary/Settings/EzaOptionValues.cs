using Snip.Eza.Code;
using Snip.Eza.Metadata;
using Snip.Eza.Render.Colours.Scale;
using Snip.Eza.Render.Colours.Theme;
using Snip.Eza.Render.Names;
using Snip.Eza.Sorting;

namespace Snip.Eza.Settings;

/// <summary>
/// Reads the values eza's options were given, which <c>Snip.Eza.Options</c> has already checked, into the part libraries'
/// types. Measured on eza 0.23.5: <c>newest</c>, <c>new</c> and <c>time</c> sort as <c>date</c> (oldest first) and
/// <c>oldest</c> and <c>old</c> as <c>age</c>; an optional value left out (<c>--icons</c>, <c>-F</c>, <c>--hyperlink</c>,
/// <c>--color</c>) means <c>auto</c>, <c>--absolute</c> alone means <c>on</c>, and
/// <c>--code</c> and <c>--loc</c> alone mean <c>both</c>.
/// </summary>
internal static class EzaOptionValues
{
    private static readonly Dictionary<string, SortField> SortFields = new(StringComparer.Ordinal)
    {
        ["name"] = SortField.Name,
        ["filename"] = SortField.Name,
        ["Name"] = SortField.NameCaseSensitive,
        ["Filename"] = SortField.NameCaseSensitive,
        [".name"] = SortField.NameIgnoringLeadingDot,
        [".Name"] = SortField.NameCaseSensitiveIgnoringLeadingDot,
        ["size"] = SortField.Size,
        ["ext"] = SortField.Extension,
        ["extension"] = SortField.Extension,
        ["Ext"] = SortField.ExtensionCaseSensitive,
        ["Extension"] = SortField.ExtensionCaseSensitive,
        ["date"] = SortField.Modified,
        ["modified"] = SortField.Modified,
        ["mod"] = SortField.Modified,
        ["newest"] = SortField.Modified,
        ["new"] = SortField.Modified,
        ["time"] = SortField.Modified,
        ["age"] = SortField.Age,
        ["oldest"] = SortField.Age,
        ["old"] = SortField.Age,
        ["changed"] = SortField.Changed,
        ["ch"] = SortField.Changed,
        ["accessed"] = SortField.Accessed,
        ["acc"] = SortField.Accessed,
        ["created"] = SortField.Created,
        ["cr"] = SortField.Created,
        ["inode"] = SortField.Inode,
        ["type"] = SortField.Type,
        ["none"] = SortField.None,
    };

    private static readonly Dictionary<string, TimeField> TimeFields = new(StringComparer.Ordinal)
    {
        ["modified"] = TimeField.Modified,
        ["mod"] = TimeField.Modified,
        ["changed"] = TimeField.Changed,
        ["ch"] = TimeField.Changed,
        ["accessed"] = TimeField.Accessed,
        ["acc"] = TimeField.Accessed,
        ["created"] = TimeField.Created,
        ["cr"] = TimeField.Created,
    };

    private static readonly Dictionary<string, DisplayWhen> Whens = new(StringComparer.Ordinal)
    {
        [string.Empty] = DisplayWhen.Auto,
        ["auto"] = DisplayWhen.Auto,
        ["always"] = DisplayWhen.Always,
        ["never"] = DisplayWhen.Never,
    };

    private static readonly Dictionary<string, CodeMode> CodeModes = new(StringComparer.Ordinal)
    {
        [string.Empty] = CodeMode.Both,
        ["both"] = CodeMode.Both,
        ["lines"] = CodeMode.Lines,
        ["percent"] = CodeMode.Percent,
    };

    private static readonly Dictionary<string, AbsoluteMode> AbsoluteModes = new(StringComparer.Ordinal)
    {
        [string.Empty] = AbsoluteMode.On,
        ["on"] = AbsoluteMode.On,
        ["off"] = AbsoluteMode.Off,
        ["follow"] = AbsoluteMode.Follow,
    };

    private static readonly Dictionary<string, ColourScaleFields> ScaleFields = new(StringComparer.Ordinal)
    {
        ["all"] = ColourScaleFields.All,
        ["age"] = ColourScaleFields.Age,
        ["size"] = ColourScaleFields.Size,
    };

    /// <summary>Reads the MODE of <c>--code</c> or <c>--loc</c>.</summary>
    /// <param name="value">The value, empty when given without one, or <see langword="null"/> when not given.</param>
    /// <returns>The mode, or <see langword="null"/> when not given.</returns>
    public static CodeMode? Code(string? value) => value is null ? null : CodeModes[value];

    /// <summary>Reads <c>-s</c>/<c>--sort</c>.</summary>
    /// <param name="value">The value, or <see langword="null"/> when not given.</param>
    /// <returns>The field; <see cref="SortField.Name"/> when not given.</returns>
    public static SortField Sort(string? value) => value is null ? SortField.Name : SortFields[value];

    /// <summary>Reads <c>-t</c>/<c>--time</c>.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The field.</returns>
    public static TimeField Time(string value) => TimeFields[value];

    /// <summary>Reads a WHEN value of <c>-F</c>, <c>--icons</c> or <c>--hyperlink</c>.</summary>
    /// <param name="value">The value, empty when given without one, or <see langword="null"/> when not given.</param>
    /// <param name="absent">The answer when the option was not given.</param>
    /// <returns>When to show the decoration.</returns>
    public static DisplayWhen When(string? value, DisplayWhen absent) => value is null ? absent : Whens[value];

    /// <summary>Reads <c>--color</c>.</summary>
    /// <param name="value">The value, empty when given without one, or <see langword="null"/> when not given.</param>
    /// <returns>When to colour.</returns>
    public static ColourWhen Colour(string? value) => When(value, DisplayWhen.Auto) switch
    {
        DisplayWhen.Always => ColourWhen.Always,
        DisplayWhen.Never => ColourWhen.Never,
        _ => ColourWhen.Auto,
    };

    /// <summary>Reads <c>--absolute</c>.</summary>
    /// <param name="value">The value, empty when given without one, or <see langword="null"/> when not given.</param>
    /// <returns>The mode; <see cref="AbsoluteMode.Off"/> when not given.</returns>
    public static AbsoluteMode Absolute(string? value) => value is null ? AbsoluteMode.Off : AbsoluteModes[value];

    /// <summary>Reads <c>--color-scale</c>'s fields.</summary>
    /// <param name="values">The values; none means every field.</param>
    /// <returns>The fields.</returns>
    public static ColourScaleFields Scale(IReadOnlyList<string> values) =>
        values.Count == 0 ? ColourScaleFields.All : values.Aggregate(ColourScaleFields.None, (fields, value) => fields | ScaleFields[value]);

    /// <summary>Reads <c>--color-scale-mode</c>.</summary>
    /// <param name="value">The value, or <see langword="null"/> when not given.</param>
    /// <returns>The mode; <see cref="ColourScaleMode.Gradient"/> unless <c>fixed</c>.</returns>
    public static ColourScaleMode ScaleMode(string? value) => value == "fixed" ? ColourScaleMode.Fixed : ColourScaleMode.Gradient;
}
