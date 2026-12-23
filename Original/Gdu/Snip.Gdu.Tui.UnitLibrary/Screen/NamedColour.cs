using System.Collections.Frozen;
using System.Globalization;

namespace Snip.Gdu.Tui.Screen;

/// <summary>The colours gdu's config file can name: tcell's names, which are the W3C's, and <c>#rrggbb</c>.</summary>
internal static class NamedColour
{
    // tcell takes the first sixteen from the terminal's palette, so that they follow the terminal's own colours.
    private static readonly string[] PaletteNames =
    [
        "black", "maroon", "green", "olive", "navy", "purple", "teal", "silver",
        "gray", "red", "lime", "yellow", "blue", "fuchsia", "aqua", "white",
    ];

    private const string OtherNames = """
        aliceblue F0F8FF antiquewhite FAEBD7 aquamarine 7FFFD4 azure F0FFFF beige F5F5DC bisque FFE4C4
        blanchedalmond FFEBCD blueviolet 8A2BE2 brown A52A2A burlywood DEB887 cadetblue 5F9EA0 chartreuse 7FFF00
        chocolate D2691E coral FF7F50 cornflowerblue 6495ED cornsilk FFF8DC crimson DC143C darkblue 00008B
        darkcyan 008B8B darkgoldenrod B8860B darkgray A9A9A9 darkgreen 006400 darkkhaki BDB76B darkmagenta 8B008B
        darkolivegreen 556B2F darkorange FF8C00 darkorchid 9932CC darkred 8B0000 darksalmon E9967A darkseagreen 8FBC8F
        darkslateblue 483D8B darkslategray 2F4F4F darkturquoise 00CED1 darkviolet 9400D3 deeppink FF1493 deepskyblue 00BFFF
        dimgray 696969 dodgerblue 1E90FF firebrick B22222 floralwhite FFFAF0 forestgreen 228B22 gainsboro DCDCDC
        ghostwhite F8F8FF gold FFD700 goldenrod DAA520 greenyellow ADFF2F honeydew F0FFF0 hotpink FF69B4
        indianred CD5C5C indigo 4B0082 ivory FFFFF0 khaki F0E68C lavender E6E6FA lavenderblush FFF0F5
        lawngreen 7CFC00 lemonchiffon FFFACD lightblue ADD8E6 lightcoral F08080 lightcyan E0FFFF lightgoldenrodyellow FAFAD2
        lightgray D3D3D3 lightgreen 90EE90 lightpink FFB6C1 lightsalmon FFA07A lightseagreen 20B2AA lightskyblue 87CEFA
        lightslategray 778899 lightsteelblue B0C4DE lightyellow FFFFE0 limegreen 32CD32 linen FAF0E6 mediumaquamarine 66CDAA
        mediumblue 0000CD mediumorchid BA55D3 mediumpurple 9370DB mediumseagreen 3CB371 mediumslateblue 7B68EE mediumspringgreen 00FA9A
        mediumturquoise 48D1CC mediumvioletred C71585 midnightblue 191970 mintcream F5FFFA mistyrose FFE4E1 moccasin FFE4B5
        navajowhite FFDEAD oldlace FDF5E6 olivedrab 6B8E23 orange FFA500 orangered FF4500 orchid DA70D6
        palegoldenrod EEE8AA palegreen 98FB98 paleturquoise AFEEEE palevioletred DB7093 papayawhip FFEFD5 peachpuff FFDAB9
        peru CD853F pink FFC0CB plum DDA0DD powderblue B0E0E6 rebeccapurple 663399 rosybrown BC8F8F
        royalblue 4169E1 saddlebrown 8B4513 salmon FA8072 sandybrown F4A460 seagreen 2E8B57 seashell FFF5EE
        sienna A0522D skyblue 87CEEB slateblue 6A5ACD slategray 708090 snow FFFAFA springgreen 00FF7F
        steelblue 4682B4 tan D2B48C thistle D8BFD8 tomato FF6347 turquoise 40E0D0 violet EE82EE
        wheat F5DEB3 whitesmoke F5F5F5 yellowgreen 9ACD32 dimgrey 696969 darkgrey A9A9A9 darkslategrey 2F4F4F
        lightgrey D3D3D3 lightslategrey 778899 slategrey 708090
        """;

    private static readonly FrozenDictionary<string, TerminalColour> Colours = ReadNames();

    /// <summary>Finds a colour as tcell's <c>GetColor</c> does.</summary>
    /// <param name="name">A name in lower case, or <c>#</c> and six hexadecimal digits.</param>
    /// <returns>The colour, or the terminal's own for any other text.</returns>
    public static TerminalColour Find(string name)
    {
        if (Colours.TryGetValue(name, out TerminalColour colour))
        {
            return colour;
        }

        return name.Length == 7 && name[0] == '#' && int.TryParse(name.AsSpan(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int rgb)
            ? TerminalColour.Rgb(rgb)
            : default;
    }

    private static FrozenDictionary<string, TerminalColour> ReadNames()
    {
        string[] words = OtherNames.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        IEnumerable<KeyValuePair<string, TerminalColour>> others = words.Chunk(2).Select(pair =>
            KeyValuePair.Create(pair[0], TerminalColour.Rgb(int.Parse(pair[1], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture))));
        return PaletteNames
            .Select((name, entry) => KeyValuePair.Create(name, TerminalColour.Palette(entry)))
            .Append(KeyValuePair.Create("grey", TerminalColour.Palette(8)))
            .Concat(others)
            .ToFrozenDictionary(StringComparer.Ordinal);
    }
}
