using Snip.Bat.Options;

namespace Snip.Bat.Pager;

/// <summary>The pager bat chooses and the arguments given with it, translated from src/pager.rs.</summary>
/// <param name="Program">The program as given.</param>
/// <param name="Arguments">The arguments given after it.</param>
/// <param name="Kind">Which pager it is.</param>
/// <param name="IsFromPagerVariable">Whether it comes from <c>PAGER</c>, which is not specific to bat: less then gets bat's own arguments in place of those given.</param>
internal sealed record BatPager(string Program, IReadOnlyList<string> Arguments, BatPagerKind Kind, bool IsFromPagerVariable)
{
    private const string DefaultPager = "less";

    // snip stands beside bat: bat refuses the name it runs under, and snip view runs as snip.
    private static readonly Dictionary<string, BatPagerKind> KindsByFileStem = new(StringComparer.Ordinal)
    {
        ["less"] = BatPagerKind.Less,
        ["more"] = BatPagerKind.WithoutColour,
        ["most"] = BatPagerKind.WithoutColour,
        ["bat"] = BatPagerKind.Bat,
        ["snip"] = BatPagerKind.Bat,
    };

    /// <summary>Chooses the pager: <c>--pager</c>, else <c>BAT_PAGER</c>, else <c>PAGER</c>, else less.</summary>
    /// <param name="option">The <c>--pager</c> value, or <see langword="null"/>.</param>
    /// <param name="readVariable">Reads an environment variable.</param>
    /// <param name="windows">Whether this is Windows, where a backslash separates folders and escapes nothing.</param>
    /// <returns>The pager, or <see langword="null"/> when the command is empty and nothing is paged.</returns>
    /// <exception cref="BatErrorException">A quote in the command is left open.</exception>
    public static BatPager? Choose(string? option, Func<string, string?> readVariable, bool windows)
    {
        string? specific = option ?? readVariable("BAT_PAGER");
        string? general = specific is null ? readVariable("PAGER") : null;
        List<string> words = Split(specific ?? general ?? DefaultPager, windows);
        return words.Count == 0 ? null : FromWords(words, general is not null, windows);
    }

    // From PAGER, less stands in for a pager that shows no colours and for bat itself.
    private static BatPager FromWords(List<string> words, bool isFromPagerVariable, bool windows)
    {
        BatPagerKind kind = KindOf(words[0], windows);
        return isFromPagerVariable && kind is (BatPagerKind.WithoutColour or BatPagerKind.Bat)
            ? new BatPager(DefaultPager, [], BatPagerKind.Less, true)
            : new BatPager(words[0], words[1..], kind, isFromPagerVariable);
    }

    private static List<string> Split(string command, bool windows)
    {
        bool split = windows ? WindowsPagerCommand.TrySplit(command, out List<string> words) : BatShellWords.TrySplit(command, out words);
        return split ? words : throw new BatErrorException("Could not parse pager command.");
    }

    private static BatPagerKind KindOf(string program, bool windows) =>
        program == "builtin" ? BatPagerKind.Builtin : KindsByFileStem.GetValueOrDefault(FileStem(program, windows));

    private static string FileStem(string program, bool windows)
    {
        string name = program[(program.LastIndexOfAny(windows ? ['/', '\\'] : ['/']) + 1)..];
        int dot = name.LastIndexOf('.');
        return dot > 0 ? name[..dot] : name;
    }
}
