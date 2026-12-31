using System.Globalization;
using System.Text;

namespace Snip.Diff.Comparison;

/// <summary>
/// Turns a regular expression in the syntax GNU diff reads, grep's basic one with its GNU extensions, into a .NET one, refusing
/// what diff refuses in diff's words. Written from the syntax's description and the pinned binary's answers (ADR-0593).
/// </summary>
internal sealed class GnuPatternTranslator
{
    private const int LongestPattern = 10_000;
    private const int DeepestNesting = 200;
    private const int MostRepeats = 32767;
    private const string TooBig = "Regular expression too big";

    // The characters that mean something by themselves, and those that do after a backslash.
    private static readonly Dictionary<char, Action<GnuPatternTranslator>> Special = new()
    {
        ['\\'] = translator => translator.ReadEscape(),
        ['.'] = translator => translator.Atom("."),
        ['['] = translator => translator.Atom(translator.brackets.Read(ref translator.at)),
        ['*'] = translator => translator.Repeat("*", "*"),
        ['^'] = translator => translator.Start(),
        ['$'] = translator => translator.End(),
        ['\n'] = translator => translator.Alternative(),
    };

    private static readonly Dictionary<char, Action<GnuPatternTranslator>> Operators = new()
    {
        ['('] = translator => translator.OpenGroup(),
        [')'] = translator => translator.CloseGroup(),
        ['|'] = translator => translator.Alternative(),
        ['+'] = translator => translator.Repeat("+", "+"),
        ['?'] = translator => translator.Repeat("?", "?"),
        ['{'] = translator => translator.Interval(),
        ['`'] = translator => translator.Place(@"\A"),
        ['\''] = translator => translator.Place(@"\z"),
        ['b'] = translator => translator.Place(@"\b"),
        ['B'] = translator => translator.Place(@"\B"),
        ['<'] = translator => translator.Place($"(?<![{translator.word}])(?=[{translator.word}])", looksAround: true),
        ['>'] = translator => translator.Place($"(?<=[{translator.word}])(?![{translator.word}])", looksAround: true),
        ['w'] = translator => translator.Atom($"[{translator.word}]"),
        ['W'] = translator => translator.Atom($"[^{translator.word}]"),
        ['s'] = translator => translator.Atom($"[{translator.space}]"),
        ['S'] = translator => translator.Atom($"[^{translator.space}]"),
    };

    private readonly string pattern;
    private readonly BracketTranslator brackets;
    private readonly StringBuilder translated = new();
    private readonly Stack<(int Start, int Number)> open = new();
    private readonly HashSet<int> closed = [];
    private readonly string word;
    private readonly string space;
    private int groups;
    private int at;

    // Where the last thing that can be repeated starts in the translation; -1 for none. Then how often it was repeated.
    private int atom = -1;
    private int repeats;

    private GnuPatternTranslator(string pattern, bool utf8)
    {
        this.pattern = pattern;
        brackets = new BracketTranslator(pattern, utf8);
        word = utf8 ? @"\w" : "a-zA-Z0-9_";
        space = utf8 ? @"\s" : @"\t-\r ";
    }

    /// <summary>Gets a value indicating whether the expression needs an engine that backtracks: it looks back or around.</summary>
    public bool Backtracks { get; private set; }

    /// <summary>Translates an expression.</summary>
    /// <param name="pattern">The expression.</param>
    /// <param name="utf8">Whether the locale is a UTF-8 one, where classes hold characters past ASCII.</param>
    /// <returns>The .NET expression, and whether it needs an engine that backtracks.</returns>
    /// <exception cref="FormatException">diff refuses it; the message is diff's.</exception>
    public static (string Expression, bool Backtracks) Translate(string pattern, bool utf8)
    {
        if (pattern.Length > LongestPattern)
        {
            throw new FormatException(TooBig);
        }

        GnuPatternTranslator translator = new(pattern, utf8);
        while (translator.at < pattern.Length)
        {
            translator.ReadOne();
        }

        return translator.open.Count > 0
            ? throw new FormatException(@"Unmatched ( or \(")
            : (translator.translated.ToString(), translator.Backtracks);
    }

    private void ReadOne()
    {
        char character = pattern[at++];
        if (Special.TryGetValue(character, out Action<GnuPatternTranslator>? read))
        {
            read(this);
        }
        else
        {
            Literal(character);
        }
    }

    private void ReadEscape()
    {
        if (at == pattern.Length)
        {
            throw new FormatException("Trailing backslash");
        }

        char character = pattern[at++];
        if (Operators.TryGetValue(character, out Action<GnuPatternTranslator>? read))
        {
            read(this);
        }
        else if (character is >= '1' and <= '9')
        {
            BackReference(character - '0');
        }
        else
        {
            Literal(character);
        }
    }

    // An escape that matches a place and no character; \< and \> look around, which needs backtracking.
    private void Place(string place, bool looksAround = false)
    {
        Backtracks |= looksAround;
        translated.Append(place);
        atom = -1;
    }

    private void Atom(string text)
    {
        atom = translated.Length;
        repeats = 0;
        translated.Append(text);
    }

    private void Literal(char character) => Atom(string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}"));

    // With nothing before it to repeat, a repeating character is itself.
    private void Repeat(string quantifier, string literal)
    {
        if (atom < 0)
        {
            foreach (char character in literal)
            {
                Literal(character);
            }

            return;
        }

        if (++repeats > DeepestNesting)
        {
            throw new FormatException(TooBig);
        }

        if (repeats > 1)
        {
            translated.Insert(atom, "(?:").Append(')');
        }

        translated.Append(quantifier);
    }

    private void Start()
    {
        bool first = at == 1 || pattern[at - 2] == '\n' || After(@"\(", at - 1) || After(@"\|", at - 1);
        if (!first)
        {
            Literal('^');
            return;
        }

        translated.Append(@"\A");
        atom = -1;
    }

    private void End()
    {
        ReadOnlySpan<char> rest = pattern.AsSpan(at);
        if (rest.Length > 0 && rest[0] != '\n' && !rest.StartsWith(@"\)") && !rest.StartsWith(@"\|"))
        {
            Literal('$');
            return;
        }

        translated.Append(@"\z");
        atom = -1;
    }

    private bool After(string text, int end) => pattern.AsSpan(0, end).EndsWith(text);

    private void Alternative()
    {
        translated.Append('|');
        atom = -1;
    }

    private void OpenGroup()
    {
        if (open.Count == DeepestNesting)
        {
            throw new FormatException(TooBig);
        }

        open.Push((translated.Length, ++groups));
        translated.Append('(');
        atom = -1;
    }

    private void CloseGroup()
    {
        if (!open.TryPop(out (int Start, int Number) group))
        {
            throw new FormatException(@"Unmatched ) or \)");
        }

        closed.Add(group.Number);
        translated.Append(')');
        atom = group.Start;
        repeats = 0;
    }

    private void BackReference(int number)
    {
        if (!closed.Contains(number))
        {
            throw new FormatException("Invalid back reference");
        }

        Backtracks = true;
        Atom(string.Create(CultureInfo.InvariantCulture, $"(?:\\{number})"));
    }

    private void Interval()
    {
        if (atom < 0)
        {
            Literal('{');
            return;
        }

        int end = pattern.IndexOf(@"\}", at, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new FormatException(@"Unmatched \{");
        }

        string quantifier = Quantifier(pattern[at..end]);
        at = end + 2;
        Repeat(quantifier, string.Empty);
    }

    // Such as 2, 2, 2,5 or ,5.
    private static string Quantifier(string content)
    {
        (int least, int most) = Bounds(content);
        return most == int.MaxValue
            ? string.Create(CultureInfo.InvariantCulture, $"{{{least},}}")
            : string.Create(CultureInfo.InvariantCulture, $"{{{least},{most}}}");
    }

    private static (int Least, int Most) Bounds(string content)
    {
        string[] parts = content.Split(',');
        if (content.Length == 0 || !AreBounds(parts))
        {
            throw InvalidContent();
        }

        int least = Count(parts[0], 0);
        int most = parts.Length == 1 ? least : Count(parts[1], int.MaxValue);
        return least > most ? throw InvalidContent() : (least, most);
    }

    private static bool AreBounds(string[] parts) => parts.Length <= 2 && parts.All(part => part.All(char.IsAsciiDigit));

    private static FormatException InvalidContent() => new(@"Invalid content of \{\}");

    private static int Count(string digits, int whenEmpty)
    {
        if (digits.Length == 0)
        {
            return whenEmpty;
        }

        return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out int count) && count <= MostRepeats
            ? count
            : throw new FormatException(TooBig);
    }
}
