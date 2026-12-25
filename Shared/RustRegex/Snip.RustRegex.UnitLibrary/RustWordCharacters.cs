using System.Globalization;
using System.Text.RegularExpressions;
using Snip.RustRegex.Structure;

namespace Snip.RustRegex;

/// <summary>
/// Writes <c>\w</c> and <c>\W</c> for .NET with the word characters of the regex crate. .NET's own <c>\w</c> leaves out some: spacing and enclosing
/// marks, letter numbers, the two joiners and the circled letters.
/// </summary>
public static class RustWordCharacters
{
    /// <summary><c>\w</c>, for outside a class.</summary>
    public const string Word = "[" + WordMembers + "]";

    private const string WordMembers = "\\w\\p{Mc}\\p{Me}\\p{Nl}\\u200C\\u200D\\u24B6-\\u24E9";

    private static readonly Regex Escape = new(@"\\(?:[pP]\{[^}]*\}|.)", RegexOptions.CultureInvariant | RegexOptions.Singleline);

    // A class cannot hold the opposite of several members, so these are named: whole categories, and the characters of two that word characters are in.
    private static readonly Lazy<string> OtherMembers = new(() =>
        string.Concat("No Z C P S".Split(' ').SelectMany(UnicodeSets.CategoriesIn).Except(["Cf", "Pc", "So"]).Select(name => $"\\p{{{name}}}"))
        + string.Concat(OthersOf("Cf").Concat(OthersOf("So")).Select(Write)));

    /// <summary>Writes a class, or an escape that stands outside one.</summary>
    /// <param name="atom">A class or an escape as .NET reads it, with its own <c>\w</c> and <c>\W</c>.</param>
    public static string Extend(string atom) => atom switch
    {
        "\\w" => Word,
        "\\W" => "[^" + WordMembers + "]",
        _ when atom[0] == '[' => ExtendMembers(atom),
        _ => atom,
    };

    /// <summary>Writes what is in a class.</summary>
    /// <param name="members">Members of a class as .NET reads them.</param>
    public static string ExtendMembers(string members) => Escape.Replace(members, escape => escape.Value switch
    {
        "\\w" => WordMembers,
        "\\W" => OtherMembers.Value,
        _ => escape.Value,
    });

    private static IEnumerable<(int First, int Last)> OthersOf(string category) =>
        CharacterSet.Of([.. UnicodeSets.Property(category, isNegated: true).Ranges, .. UnicodeSets.Perl('w', isUnicode: true).Ranges, (char.MaxValue + 1, CharacterSet.LastCodePoint)])
            .Complement(CharacterSet.LastCodePoint).Ranges;

    private static string Write((int First, int Last) range) => string.Create(CultureInfo.InvariantCulture, $"\\u{range.First:X4}-\\u{range.Last:X4}");
}
