using System.Text;
using Snip.RustRegex.Structure;

namespace Snip.Ripgrep.Matcher.Pcre2;

/// <summary>Reads what follows <c>\p</c> or <c>\P</c>.</summary>
/// <param name="cursor">Where the pattern is read.</param>
internal sealed class Pcre2PropertyReader(Pcre2Cursor cursor)
{
    /// <summary>The length at which PCRE2 gives up on a name, without the spaces, hyphens and underscores it passes over.</summary>
    private const int LongestName = 48;

    private const string Malformed = "malformed \\P or \\p sequence";

    /// <summary>What PCRE2 stops at in a name, as it does at everything outside ASCII. Other signs only make a name unknown.</summary>
    private const string NeverInNames = "!\"#$%{|~";

    private const string PassedOver = " -_";

    private static readonly string[] CasedNames = ["l&", "lc"];
    private static readonly string[] CasedLetters = ["Lu", "Ll", "Lt"];

    // The names of classes that have other names here.
    private static readonly Dictionary<string, (string Name, bool IsUnicode)> Classes = new(StringComparer.Ordinal)
    {
        ["ascii"] = ("ascii", true),
        ["ahex"] = ("xdigit", false),
        ["asciihexdigit"] = ("xdigit", false),
        ["hex"] = ("xdigit", true),
        ["hexdigit"] = ("xdigit", true),
        ["xan"] = ("alnum", true),
        ["xps"] = ("space", true),
        ["xsp"] = ("space", true),
        ["xwd"] = ("word", true),
    };

    /// <summary>Reads the property.</summary>
    /// <param name="ignoresCase">Whether case is ignored: an uppercase letter is then any letter that has a case.</param>
    /// <returns>The characters that have it.</returns>
    public CharacterClass Read(bool ignoresCase)
    {
        int start = cursor.Index;
        string name = ReadName();
        bool isNegated = name.StartsWith('^');
        name = isNegated ? name[1..] : name;
        CharacterClass? found = Find(name, ignoresCase);
        if (found is null)
        {
            cursor.Require(Pcre2PropertyNames.Contains(name), "unknown property after \\P or \\p");
            cursor.RefuseUnsupported(start, $"the property {cursor.Pattern[start..cursor.Index]}");
        }

        return isNegated ? found.Negate() : found;
    }

    private static CharacterClass? Find(string name, bool ignoresCase)
    {
        string? category = Pcre2Characters.FindCategory(name);
        if (CasedNames.Contains(name) || (ignoresCase && CasedLetters.Contains(category)))
        {
            return Pcre2Characters.OfCategories(CasedLetters);
        }

        return category is null ? FindOther(name) : Pcre2Characters.OfCategories(category);
    }

    private static CharacterClass? FindOther(string name)
    {
        if (Classes.TryGetValue(name, out (string Name, bool IsUnicode) named))
        {
            return Pcre2Characters.Named(named.Name, named.IsUnicode);
        }

        return name switch
        {
            "any" => CharacterClass.Of(CharacterSet.Of()).Negate(),
            "xuc" => CharacterClass.Of(CharacterSet.Of(('$', '$'), ('@', '@'), ('`', '`'), (0xA0, 0xD7FF), (0xE000, CharacterSet.LastCodePoint))),
            _ => null,
        };
    }

    /// <summary>Reads one letter, or a name in braces. The name is in lowercase, and has none of the characters PCRE2 passes over.</summary>
    private string ReadName()
    {
        if (!cursor.Take("{"))
        {
            return ReadOneLetter();
        }

        StringBuilder name = new();
        while (!cursor.Take("}"))
        {
            RequireWellFormed(!cursor.IsAtEnd);
            char character = TakeNameCharacter();
            name.Append(PassedOver.Contains(character) ? string.Empty : char.ToLowerInvariant(character).ToString());

            // The caret that negates does not count.
            RequireWellFormed(name.Length <= LongestName || (name.Length == LongestName + 1 && name[0] == '^'));
        }

        return name.ToString();
    }

    private string ReadOneLetter()
    {
        // PCRE2 has read one byte when it finds that it is no letter.
        char letter = cursor.Current;
        if (!char.IsAsciiLetter(letter))
        {
            throw new Pcre2Fault(cursor.Pattern, cursor.Index, Malformed, BytesPast: 1).ToException();
        }

        cursor.Index++;
        return char.ToLowerInvariant(letter).ToString();
    }

    private char TakeNameCharacter()
    {
        char character = cursor.Current;
        if (character > '~' || NeverInNames.Contains(character))
        {
            throw new Pcre2Fault(cursor.Pattern, cursor.Index, Malformed, BytesPast: 1).ToException();
        }

        cursor.Index++;
        return character;
    }

    private void RequireWellFormed(bool isWellFormed) => cursor.Require(isWellFormed, Malformed);
}
