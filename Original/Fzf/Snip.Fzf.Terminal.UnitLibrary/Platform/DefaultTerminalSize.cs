using System.Globalization;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform;

/// <summary>The size fzf 0.76.0 takes when the terminal does not say (<c>updateTerminalSize</c> in <c>src/tui</c>, MIT).</summary>
internal static class DefaultTerminalSize
{
    /// <summary><c>COLUMNS</c> by <c>LINES</c>, each 80 and 24 when it is not a positive number.</summary>
    public static TerminalSize From(Func<string, string?> readEnvironmentVariable) =>
        new(PositiveOr(readEnvironmentVariable("COLUMNS"), 80), PositiveOr(readEnvironmentVariable("LINES"), 24));

    private static int PositiveOr(string? value, int otherwise) =>
        int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int number) && number > 0 ? number : otherwise;
}
