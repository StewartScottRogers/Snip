using System.Globalization;

namespace Snip.Eza.Render.Colours.Theme;

/// <summary>One terminal style as eza writes it: SGR attributes, a background and a foreground colour.</summary>
/// <param name="Attributes">The attributes the style switches on.</param>
/// <param name="Foreground">The foreground colour's SGR parameters (such as <c>33</c> or <c>38;5;125</c>), or <see langword="null"/> for none.</param>
/// <param name="Background">The background colour's SGR parameters (such as <c>43</c>), or <see langword="null"/> for none.</param>
/// <remarks>
/// Measured on eza 0.23.5 with <c>EZA_COLORS="di=33;43;4;1;3;2;5;7;8;9"</c>: the prefix lists the attributes in code order,
/// then the background, then the foreground (<c>ESC[1;2;3;4;5;7;8;9;43;33m</c>), whatever order they were given in.
/// </remarks>
public sealed record AnsiStyle(AnsiAttributes Attributes, string? Foreground = null, string? Background = null)
{
    /// <summary>The escape that ends every coloured span: <c>ESC[0m</c>.</summary>
    public const string Reset = "\u001b[0m";

    private static readonly (AnsiAttributes Attribute, string Code)[] AttributeCodes =
    [
        (AnsiAttributes.Bold, "1"),
        (AnsiAttributes.Dimmed, "2"),
        (AnsiAttributes.Italic, "3"),
        (AnsiAttributes.Underline, "4"),
        (AnsiAttributes.Blink, "5"),
        (AnsiAttributes.Reverse, "7"),
        (AnsiAttributes.Hidden, "8"),
        (AnsiAttributes.Strikethrough, "9"),
    ];

    /// <summary>The style that writes no escape at all.</summary>
    public static AnsiStyle Plain { get; } = new(AnsiAttributes.None);

    /// <summary>Gets whether the style has no attribute and no colour, so text in it is written bare.</summary>
    public bool IsPlain => Attributes == AnsiAttributes.None && Foreground is null && Background is null;

    /// <summary>Gets the escape that switches the style on, or the empty string for a plain style.</summary>
    public string Prefix => Escape(Codes(Attributes, Background, Foreground));

    /// <summary>Writes <paramref name="text"/> in this style: the prefix, the text and <see cref="Reset"/>, or the bare text when the style is plain.</summary>
    /// <param name="text">The text to style.</param>
    /// <returns>The styled text.</returns>
    public string Paint(string text) => IsPlain ? text : Prefix + text + Reset;

    /// <summary>
    /// Returns the escape eza writes between two adjacent spans, as in its permissions column
    /// (<c>ESC[1;33mrESC[31mwESC[4;32mxESC[0m</c>): only what changes when nothing has to be switched off,
    /// otherwise <see cref="Reset"/> and the whole prefix of <paramref name="to"/>.
    /// </summary>
    /// <param name="from">The style of the span before.</param>
    /// <param name="to">The style of the span after.</param>
    /// <returns>The escape to write between the spans, possibly empty.</returns>
    public static string Infix(AnsiStyle from, AnsiStyle to)
    {
        ArgumentNullException.ThrowIfNull(from);
        ArgumentNullException.ThrowIfNull(to);
        if (to.IsPlain)
        {
            return from.IsPlain ? string.Empty : Reset;
        }

        return SwitchesSomethingOff(from, to)
            ? Reset + to.Prefix
            : Escape(Codes(to.Attributes & ~from.Attributes, Changed(from.Background, to.Background), Changed(from.Foreground, to.Foreground)));
    }

    /// <summary>Reads a style from SGR codes separated by <c>;</c>, such as <c>1;4;33</c>; the empty string is <see cref="Plain"/>.</summary>
    /// <param name="codes">Attribute codes 1 to 9 (not 6), foreground codes 30 to 37 and 90 to 97, background codes 40 to 47 and 100 to 107.</param>
    /// <returns>The style.</returns>
    /// <exception cref="FormatException">A code is none of those.</exception>
    internal static AnsiStyle FromCodes(string codes)
    {
        AnsiStyle style = Plain;
        foreach (string code in codes.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            style = WithCode(style, code);
        }

        return style;
    }

    private static AnsiStyle WithCode(AnsiStyle style, string code)
    {
        int number = int.Parse(code, NumberStyles.None, CultureInfo.InvariantCulture);
        if (IsColour(number, 30))
        {
            return style with { Foreground = code };
        }

        if (IsColour(number, 40))
        {
            return style with { Background = code };
        }

        AnsiAttributes attribute = AttributeCodes.FirstOrDefault(pair => pair.Code == code).Attribute;
        return attribute != AnsiAttributes.None
            ? style with { Attributes = style.Attributes | attribute }
            : throw new FormatException($"'{code}' is not an SGR code eza's default theme uses.");
    }

    private static bool IsColour(int number, int normalBase) =>
        (number >= normalBase && number <= normalBase + 7) || (number >= normalBase + 60 && number <= normalBase + 67);

    private static bool SwitchesSomethingOff(AnsiStyle from, AnsiStyle to) =>
        (from.Attributes & ~to.Attributes) != AnsiAttributes.None
        || (from.Foreground is not null && to.Foreground is null)
        || (from.Background is not null && to.Background is null);

    private static string? Changed(string? before, string? after) => before == after ? null : after;

    private static List<string> Codes(AnsiAttributes attributes, string? background, string? foreground)
    {
        List<string> codes = [.. AttributeCodes.Where(pair => attributes.HasFlag(pair.Attribute)).Select(pair => pair.Code)];
        if (background is not null)
        {
            codes.Add(background);
        }

        if (foreground is not null)
        {
            codes.Add(foreground);
        }

        return codes;
    }

    private static string Escape(List<string> codes) => codes.Count == 0 ? string.Empty : "\u001b[" + string.Join(';', codes) + "m";
}
