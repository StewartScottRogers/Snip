using System.Globalization;

namespace Snip.Miller.Options;

/// <summary>
/// Which colour arguments Miller 6.24.0 accepts (measured with <c>--key-color</c>): one or
/// more parts joined by <c>-</c>, each a colour name from <c>mlr --list-color-names</c>,
/// <c>plain</c>, or a decimal integer that fits 64 bits (an optional <c>+</c>, no spaces).
/// </summary>
internal static class MillerColorNames
{
    private static readonly HashSet<string> Names = new(
        ("plain bold underline reverse aqua aquamarine1 aquamarine3 black blue blue1 blue3 blueviolet " +
        "cadetblue chartreuse1 chartreuse2 chartreuse3 chartreuse4 cornflowerblue cornsilk1 cyan1 cyan2 " +
        "cyan3 darkblue darkcyan darkgoldenrod darkgreen darkkhaki darkmagenta darkolivegreen1 " +
        "darkolivegreen2 darkolivegreen3 darkorange darkorange3 darkred darkseagreen darkseagreen1 " +
        "darkseagreen2 darkseagreen3 darkseagreen4 darkslategray1 darkslategray2 darkslategray3 " +
        "darkturquoise darkviolet deeppink1 deeppink2 deeppink3 deeppink4 deepskyblue1 deepskyblue2 " +
        "deepskyblue3 deepskyblue4 dodgerblue1 dodgerblue2 dodgerblue3 fuchsia gold1 gold3 green green1 " +
        "green3 green4 greenyellow grey grey0 grey100 grey11 grey15 grey19 grey23 grey27 grey3 grey30 " +
        "grey35 grey37 grey39 grey42 grey46 grey50 grey53 grey54 grey58 grey62 grey63 grey66 grey69 " +
        "grey7 grey70 grey74 grey78 grey82 grey84 grey85 grey89 grey93 honeydew2 hotpink hotpink2 " +
        "hotpink3 indianred indianred1 khaki1 khaki3 lightcoral lightcyan1 lightcyan3 lightgoldenrod1 " +
        "lightgoldenrod2 lightgoldenrod3 lightgreen lightpink1 lightpink3 lightpink4 lightsalmon1 " +
        "lightsalmon3 lightseagreen lightskyblue1 lightskyblue3 lightslateblue lightslategrey " +
        "lightsteelblue lightsteelblue1 lightsteelblue3 lightyellow3 lime magenta1 magenta2 magenta3 " +
        "maroon mediumorchid mediumorchid1 mediumorchid3 mediumpurple mediumpurple1 mediumpurple2 " +
        "mediumpurple3 mediumpurple4 mediumspringgreen mediumturquoise mediumvioletred mistyrose1 " +
        "mistyrose3 navajowhite1 navajowhite3 navy navyblue olive orange1 orange3 orange4 orangered1 " +
        "orchid orchid1 orchid2 palegreen1 palegreen3 paleturquoise1 paleturquoise4 palevioletred1 pink1 " +
        "pink3 plum1 plum2 plum3 plum4 purple purple3 purple4 red red1 red3 rosybrown royalblue1 salmon1 " +
        "sandybrown seagreen1 seagreen2 seagreen3 silver skyblue1 skyblue2 skyblue3 slateblue1 " +
        "slateblue3 springgreen1 springgreen2 springgreen3 springgreen4 steelblue steelblue1 steelblue3 " +
        "tan teal thistle1 thistle3 turquoise2 turquoise4 violet wheat1 wheat4 white yellow yellow1 " +
        "yellow2 yellow3 yellow4").Split(' '),
        StringComparer.Ordinal);

    /// <summary>Says whether Miller accepts <paramref name="argument"/> as a colour.</summary>
    public static bool IsValid(string argument)
        => argument.Split('-').All(IsValidPart);

    private static bool IsValidPart(string part)
        => Names.Contains(part)
            || long.TryParse(part, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);
}
