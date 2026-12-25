using System.Collections.Concurrent;
using System.Globalization;
using System.Text;

namespace Snip.RustRegex.Structure;

/// <summary>The sets behind <c>\w</c>, <c>\d</c>, <c>\s</c> and <c>\p{...}</c>, from .NET's Unicode tables, and simple case folding.</summary>
public static class UnicodeSets
{
    /// <summary>The most code points a set may hold to have its case partners looked up. They hardly change the size of a larger one.</summary>
    private const int MostToFold = 1000;

    private const int EndOfScannedPlanes = 0x40000;
    private const int FirstTag = 0xE0000;
    private const int LastTag = 0xE0FFF;

    /// <summary>The short name of each <see cref="UnicodeCategory"/>, in its order.</summary>
    private static readonly string[] CategoryNames =
    [
        "Lu", "Ll", "Lt", "Lm", "Lo", "Mn", "Mc", "Me", "Nd", "Nl", "No", "Zs", "Zl", "Zp", "Cc",
        "Cf", "Cs", "Co", "Pc", "Pd", "Ps", "Pe", "Pi", "Pf", "Po", "Sm", "Sc", "Sk", "So", "Cn",
    ];

    private static readonly Lazy<CharacterSet[]> Categories = new(ScanCategories);

    // At most each category, each first letter and the letters, as they are and negated.
    private static readonly ConcurrentDictionary<(string Name, bool IsNegated), CharacterSet> Properties = new();

    private static readonly Dictionary<char, Lazy<CharacterSet>> UnicodePerl = WithComplements(
        CharacterSet.LastCodePoint,
        () => CharacterSet.Of(
        [
            .. new[] { "L", "M", "Nd", "Nl", "Pc" }.SelectMany(name => Property(name, isNegated: false).Ranges),
            (0x200C, 0x200D), (0x24B6, 0x24E9), (0x1F130, 0x1F149), (0x1F150, 0x1F169), (0x1F170, 0x1F189),
        ]),
        () => Property("Nd", isNegated: false),
        () => CharacterSet.Of(
            ('\t', '\r'), (' ', ' '), (0x85, 0x85), (0xA0, 0xA0), (0x1680, 0x1680), (0x2000, 0x200A), (0x2028, 0x2029), (0x202F, 0x202F), (0x205F, 0x205F), (0x3000, 0x3000)));

    private static readonly Dictionary<char, Lazy<CharacterSet>> AsciiPerl = WithComplements(
        byte.MaxValue,
        () => AsciiClasses.Find("word")!,
        () => AsciiClasses.Find("digit")!,
        () => AsciiClasses.Find("space")!);

    /// <summary>What <c>\w</c>, <c>\d</c>, <c>\s</c> or one of their opposites matches.</summary>
    /// <param name="letter">The letter.</param>
    /// <param name="isUnicode">Whether it is not held to ASCII.</param>
    public static CharacterSet Perl(char letter, bool isUnicode) => (isUnicode ? UnicodePerl : AsciiPerl)[letter].Value;

    /// <summary>What a general category matches, such as <c>Lu</c> or <c>L</c>. For another property it is the letters, a set as large as most.</summary>
    /// <param name="name">The category's short name.</param>
    /// <param name="isNegated">Whether it is the opposite that is wanted.</param>
    public static CharacterSet Property(string name, bool isNegated)
    {
        bool isKnown = name.Length > 0 && CategoryNames.Any(category => category.StartsWith(name, StringComparison.Ordinal));
        return Properties.GetOrAdd((isKnown ? name : "L", isNegated), key => key.IsNegated
            ? Property(key.Name, isNegated: false).Complement(CharacterSet.LastCodePoint)
            : CharacterSet.Of(CategoryNames.Zip(Categories.Value).Where(category => category.First.StartsWith(key.Name, StringComparison.Ordinal)).SelectMany(category => category.Second.Ranges)));
    }

    /// <summary>The short names of the categories that a name such as <c>L</c> takes in.</summary>
    /// <param name="name">The start of their names.</param>
    internal static IEnumerable<string> CategoriesIn(string name) => CategoryNames.Where(category => category.StartsWith(name, StringComparison.Ordinal));

    /// <summary>A set with the other case of each of its letters.</summary>
    /// <param name="set">The set.</param>
    /// <param name="isUnicode">Whether letters other than ASCII's have a case.</param>
    public static CharacterSet Fold(CharacterSet set, bool isUnicode)
    {
        if (set.Count > MostToFold)
        {
            return set;
        }

        IEnumerable<int> all = set.Ranges.SelectMany(range => Enumerable.Range(range.First, range.Last - range.First + 1));
        return CharacterSet.Of(all.SelectMany(codePoint => PartnersOf(codePoint, isUnicode)).Select(partner => (partner, partner)));
    }

    private static int[] PartnersOf(int codePoint, bool isUnicode)
    {
        if (!Rune.IsValid(codePoint) || !(isUnicode || codePoint < 0x80))
        {
            return [codePoint];
        }

        Rune rune = new(codePoint);
        int lower = Rune.ToLowerInvariant(rune).Value;
        return [codePoint, lower, Rune.ToUpperInvariant(rune).Value, .. isUnicode ? ThirdForm(lower) : []];
    }

    // The long s and the Kelvin and Angstrom signs, which no letter is turned into.
    private static int[] ThirdForm(int lower) => lower switch
    {
        's' => [0x17F],
        'k' => [0x212A],
        0xE5 => [0x212B],
        _ => [],
    };

    private static Dictionary<char, Lazy<CharacterSet>> WithComplements(int last, Func<CharacterSet> word, Func<CharacterSet> digit, Func<CharacterSet> space)
    {
        Dictionary<char, Lazy<CharacterSet>> sets = new() { ['w'] = new(word), ['d'] = new(digit), ['s'] = new(space) };
        foreach (char letter in "wds")
        {
            Lazy<CharacterSet> set = sets[letter];
            sets.Add(char.ToUpperInvariant(letter), new(() => set.Value.Complement(last)));
        }

        return sets;
    }

    /// <summary>Sorts the code points by category. The planes that hold no assigned characters are not looked at.</summary>
    private static CharacterSet[] ScanCategories()
    {
        List<(int First, int Last)>[] ranges = [.. CategoryNames.Select(_ => new List<(int First, int Last)>())];
        for (int codePoint = 0; codePoint <= LastTag; codePoint++)
        {
            codePoint = codePoint == EndOfScannedPlanes ? FirstTag : codePoint;
            Add(ranges[(int)CharUnicodeInfo.GetUnicodeCategory(codePoint)], codePoint);
        }

        ranges[(int)UnicodeCategory.OtherNotAssigned].AddRange([(EndOfScannedPlanes, FirstTag - 1), (LastTag + 1, 0xEFFFF), (0xFFFFE, 0xFFFFF), (0x10FFFE, 0x10FFFF)]);
        ranges[(int)UnicodeCategory.PrivateUse].AddRange([(0xF0000, 0xFFFFD), (0x100000, 0x10FFFD)]);
        return [.. ranges.Select(found => CharacterSet.Of(found))];
    }

    private static void Add(List<(int First, int Last)> category, int codePoint)
    {
        if (category.Count > 0 && category[^1].Last == codePoint - 1)
        {
            category[^1] = (category[^1].First, codePoint);
        }
        else
        {
            category.Add((codePoint, codePoint));
        }
    }
}
