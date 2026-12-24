using System.Globalization;

namespace Snip.Miller.Options;

/// <summary>
/// The colour names Miller 6.24.0 knows (<c>mlr --list-color-names</c>) and the colour arguments it accepts (measured with
/// <c>--key-color</c>): one or more parts joined by <c>-</c>, each a colour name, <c>plain</c>, <c>bold</c>,
/// <c>underline</c>, <c>reverse</c>, or a decimal integer that fits 64 bits (an optional <c>+</c>, no spaces).
/// </summary>
public static class MillerColorNames
{
    /// <summary>Gets the named colours with their codes, in the order <c>mlr --list-color-names</c> lists them.</summary>
    public static IReadOnlyList<MillerNamedColor> Colors { get; } =
    [
        new("aqua", 14),
        new("aquamarine1", 122),
        new("aquamarine3", 79),
        new("black", 0),
        new("blue", 12),
        new("blue1", 21),
        new("blue3", 19),
        new("blueviolet", 57),
        new("cadetblue", 72),
        new("chartreuse1", 118),
        new("chartreuse2", 112),
        new("chartreuse3", 70),
        new("chartreuse4", 64),
        new("cornflowerblue", 69),
        new("cornsilk1", 230),
        new("cyan1", 51),
        new("cyan2", 50),
        new("cyan3", 43),
        new("darkblue", 18),
        new("darkcyan", 36),
        new("darkgoldenrod", 136),
        new("darkgreen", 22),
        new("darkkhaki", 143),
        new("darkmagenta", 90),
        new("darkolivegreen1", 191),
        new("darkolivegreen2", 155),
        new("darkolivegreen3", 107),
        new("darkorange", 208),
        new("darkorange3", 130),
        new("darkred", 52),
        new("darkseagreen", 108),
        new("darkseagreen1", 158),
        new("darkseagreen2", 151),
        new("darkseagreen3", 115),
        new("darkseagreen4", 65),
        new("darkslategray1", 123),
        new("darkslategray2", 87),
        new("darkslategray3", 116),
        new("darkturquoise", 44),
        new("darkviolet", 128),
        new("deeppink1", 198),
        new("deeppink2", 197),
        new("deeppink3", 161),
        new("deeppink4", 125),
        new("deepskyblue1", 39),
        new("deepskyblue2", 38),
        new("deepskyblue3", 31),
        new("deepskyblue4", 23),
        new("dodgerblue1", 33),
        new("dodgerblue2", 27),
        new("dodgerblue3", 26),
        new("fuchsia", 13),
        new("gold1", 220),
        new("gold3", 142),
        new("green", 2),
        new("green1", 46),
        new("green3", 34),
        new("green4", 28),
        new("greenyellow", 154),
        new("grey", 8),
        new("grey0", 16),
        new("grey100", 231),
        new("grey11", 234),
        new("grey15", 235),
        new("grey19", 236),
        new("grey23", 237),
        new("grey27", 238),
        new("grey3", 232),
        new("grey30", 239),
        new("grey35", 240),
        new("grey37", 59),
        new("grey39", 241),
        new("grey42", 242),
        new("grey46", 243),
        new("grey50", 244),
        new("grey53", 102),
        new("grey54", 245),
        new("grey58", 246),
        new("grey62", 247),
        new("grey63", 139),
        new("grey66", 248),
        new("grey69", 145),
        new("grey7", 233),
        new("grey70", 249),
        new("grey74", 250),
        new("grey78", 251),
        new("grey82", 252),
        new("grey84", 188),
        new("grey85", 253),
        new("grey89", 254),
        new("grey93", 255),
        new("honeydew2", 194),
        new("hotpink", 205),
        new("hotpink2", 169),
        new("hotpink3", 132),
        new("indianred", 131),
        new("indianred1", 203),
        new("khaki1", 228),
        new("khaki3", 185),
        new("lightcoral", 210),
        new("lightcyan1", 195),
        new("lightcyan3", 152),
        new("lightgoldenrod1", 227),
        new("lightgoldenrod2", 186),
        new("lightgoldenrod3", 179),
        new("lightgreen", 119),
        new("lightpink1", 217),
        new("lightpink3", 174),
        new("lightpink4", 95),
        new("lightsalmon1", 216),
        new("lightsalmon3", 137),
        new("lightseagreen", 37),
        new("lightskyblue1", 153),
        new("lightskyblue3", 109),
        new("lightslateblue", 105),
        new("lightslategrey", 103),
        new("lightsteelblue", 147),
        new("lightsteelblue1", 189),
        new("lightsteelblue3", 146),
        new("lightyellow3", 187),
        new("lime", 10),
        new("magenta1", 201),
        new("magenta2", 165),
        new("magenta3", 127),
        new("maroon", 1),
        new("mediumorchid", 134),
        new("mediumorchid1", 171),
        new("mediumorchid3", 133),
        new("mediumpurple", 104),
        new("mediumpurple1", 141),
        new("mediumpurple2", 135),
        new("mediumpurple3", 97),
        new("mediumpurple4", 60),
        new("mediumspringgreen", 49),
        new("mediumturquoise", 80),
        new("mediumvioletred", 126),
        new("mistyrose1", 224),
        new("mistyrose3", 181),
        new("navajowhite1", 223),
        new("navajowhite3", 144),
        new("navy", 4),
        new("navyblue", 17),
        new("olive", 3),
        new("orange1", 214),
        new("orange3", 172),
        new("orange4", 58),
        new("orangered1", 202),
        new("orchid", 170),
        new("orchid1", 213),
        new("orchid2", 212),
        new("palegreen1", 121),
        new("palegreen3", 114),
        new("paleturquoise1", 159),
        new("paleturquoise4", 66),
        new("palevioletred1", 211),
        new("pink1", 218),
        new("pink3", 175),
        new("plum1", 219),
        new("plum2", 183),
        new("plum3", 176),
        new("plum4", 96),
        new("purple", 129),
        new("purple3", 56),
        new("purple4", 54),
        new("red", 9),
        new("red1", 196),
        new("red3", 124),
        new("rosybrown", 138),
        new("royalblue1", 63),
        new("salmon1", 209),
        new("sandybrown", 215),
        new("seagreen1", 84),
        new("seagreen2", 83),
        new("seagreen3", 78),
        new("silver", 7),
        new("skyblue1", 117),
        new("skyblue2", 111),
        new("skyblue3", 74),
        new("slateblue1", 99),
        new("slateblue3", 61),
        new("springgreen1", 48),
        new("springgreen2", 42),
        new("springgreen3", 35),
        new("springgreen4", 29),
        new("steelblue", 67),
        new("steelblue1", 75),
        new("steelblue3", 68),
        new("tan", 180),
        new("teal", 6),
        new("thistle1", 225),
        new("thistle3", 182),
        new("turquoise2", 45),
        new("turquoise4", 30),
        new("violet", 177),
        new("wheat1", 229),
        new("wheat4", 101),
        new("white", 15),
        new("yellow", 11),
        new("yellow1", 226),
        new("yellow2", 190),
        new("yellow3", 148),
        new("yellow4", 100),
    ];

    // Declared after Colors: static initializers run in textual order.
    private static readonly Dictionary<string, string> EscapesByName = new(
        Colors.Select(color => KeyValuePair.Create(color.Name, EscapeOf(color.Code)))
            .Concat([new("plain", string.Empty), new("bold", "\u001b[1m"), new("underline", "\u001b[4m"), new("reverse", "\u001b[7m")]),
        StringComparer.Ordinal);

    /// <summary>Says whether Miller accepts <paramref name="argument"/> as a colour.</summary>
    /// <param name="argument">The argument of a flag such as <c>--key-color</c>.</param>
    /// <returns><see langword="true"/> when Miller accepts it.</returns>
    public static bool IsValid(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        return Escapes(argument) is not null;
    }

    /// <summary>Gives the terminal escapes Miller writes before a text of a colour, measured with <c>--key-color</c>.</summary>
    /// <param name="argument">A colour as a flag such as <c>--key-color</c> or a variable such as <c>MLR_KEY_COLOR</c> gives it.</param>
    /// <returns>
    /// The escapes of its parts in order, made here and holding nothing of <paramref name="argument"/>; empty for <c>plain</c>;
    /// <see langword="null"/> when Miller does not accept it.
    /// </returns>
    public static string? Escapes(string argument)
    {
        ArgumentNullException.ThrowIfNull(argument);
        string?[] escapes = [.. argument.Split('-').Select(EscapeOfPart)];
        return escapes.Contains(null) ? null : string.Concat(escapes);
    }

    private static string? EscapeOfPart(string part)
    {
        if (EscapesByName.TryGetValue(part, out string? escape))
        {
            return escape;
        }

        return long.TryParse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long code) ? EscapeOf(code) : null;
    }

    // The first sixteen are the terminal's own colours, dark then bright. Miller keeps the last byte of a code over 255.
    private static string EscapeOf(long code) => code switch
    {
        < 8 => $"\u001b[0;{30 + code}m",
        < 16 => $"\u001b[1;{30 + code - 8}m",
        _ => $"\u001b[1;38;5;{code & 0xFF}m",
    };
}
