using System.Globalization;
using Snip.Fzf.Terminal.Model;

namespace Snip.Fzf.Terminal.Platform.Unix;

/// <summary>What <c>stty</c> is asked and how its answers read, with only settings Linux and macOS both have.</summary>
internal static class SttyArguments
{
    /// <summary>Prints every setting as one argument that <c>stty</c> takes back to restore them.</summary>
    public static readonly IReadOnlyList<string> Save = ["-g"];

    /// <summary>Prints the size as rows and columns.</summary>
    public static readonly IReadOnlyList<string> Size = ["size"];

    /// <summary>
    /// The settings fzf makes through Go's <c>term.MakeRaw</c>, flag by flag. Not <c>raw</c>, whose meaning differs
    /// between Linux and macOS and which leaves echo on.
    /// </summary>
    public static readonly IReadOnlyList<string> Raw =
    [
        "-ignbrk", "-brkint", "-parmrk", "-istrip", "-inlcr", "-igncr", "-icrnl", "-ixon",
        "-opost",
        "-echo", "-echonl", "-icanon", "-isig", "-iexten",
        "cs8", "-parenb",
        "min", "1", "time", "0",
    ];

    /// <summary>Reads the answer to <see cref="Size"/>.</summary>
    /// <param name="output">What <c>stty size</c> printed.</param>
    /// <returns>The size, or null when it is not two positive numbers (a terminal nobody has sized says <c>0 0</c>).</returns>
    public static TerminalSize? ParseSize(string output)
    {
        int[] numbers = [.. output.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(PositiveOrZero)];
        return numbers is [> 0 and int rows, > 0 and int columns] ? new TerminalSize(columns, rows) : null;
    }

    private static int PositiveOrZero(string text) =>
        int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out int number) ? number : 0;
}
