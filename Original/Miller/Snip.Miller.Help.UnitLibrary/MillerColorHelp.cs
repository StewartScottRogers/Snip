using System.Globalization;
using Snip.Miller.Options;

namespace Snip.Miller.Help;

/// <summary>What mlr 6.24.0 prints for <c>--list-color-codes</c> and <c>--list-color-names</c>. Both colour their lists even when nothing else is coloured.</summary>
public static class MillerColorHelp
{
    private const int CodesPerLine = 16;

    /// <summary>Gives the 256 codes, each in its own colour, 16 to a line.</summary>
    /// <returns>The text of <c>mlr --list-color-codes</c>.</returns>
    public static string ColorCodes() =>
        "Available color codes:\n" + string.Concat(Enumerable.Range(0, 256).Chunk(CodesPerLine).Select(codes => string.Join(' ', codes.Select(ColoredCode)) + "\n"));

    /// <summary>Gives the names, each in its own colour and followed by its code.</summary>
    /// <returns>The text of <c>mlr --list-color-names</c>.</returns>
    public static string ColorNames() =>
        "Available color names:\n\u001b[1mbold\u001b[0m\n\u001b[4munderline\u001b[0m\n\u001b[7mreverse\u001b[0m\n"
        + string.Concat(MillerColorNames.Colors.Select(color => string.Create(CultureInfo.InvariantCulture, $"{Start(color.Code)}{color.Name,-20}\u001b[0m {color.Code}\n")));

    private static string ColoredCode(int code) => string.Create(CultureInfo.InvariantCulture, $"{Start(code)}{code,3}\u001b[0m");

    private static string Start(int code) => code switch
    {
        < 8 => string.Create(CultureInfo.InvariantCulture, $"\u001b[0;{30 + code}m"),
        < 16 => string.Create(CultureInfo.InvariantCulture, $"\u001b[1;{22 + code}m"),
        _ => string.Create(CultureInfo.InvariantCulture, $"\u001b[1;38;5;{code}m"),
    };
}
