using System.Globalization;
using System.Text;

namespace Snip.Diff.Comparison;

/// <summary>Turns a bracket expression of a GNU regular expression, such as <c>[^a-z[:digit:]]</c>, into a .NET set.</summary>
/// <param name="pattern">The whole expression.</param>
/// <param name="utf8">Whether the locale is a UTF-8 one.</param>
internal sealed class BracketTranslator(string pattern, bool utf8)
{
    private static readonly Dictionary<string, (string Ascii, string Wide)> Classes = new()
    {
        ["alnum"] = ("a-zA-Z0-9", @"\p{L}\p{Nd}"),
        ["alpha"] = ("a-zA-Z", @"\p{L}"),
        ["blank"] = (@" \t", @" \t\p{Zs}"),
        ["cntrl"] = (@"\x00-\x1f\x7f", @"\p{Cc}"),
        ["digit"] = ("0-9", "0-9"),
        ["graph"] = ("!-~", @"\p{L}\p{M}\p{N}\p{P}\p{S}"),
        ["lower"] = ("a-z", @"\p{Ll}"),
        ["print"] = (" -~", @"\p{L}\p{M}\p{N}\p{P}\p{S}\p{Zs}"),
        ["punct"] = (@"!-/:-@\[-`{-~", @"\p{P}\p{S}"),
        ["space"] = (@"\t-\r ", @"\s"),
        ["upper"] = ("A-Z", @"\p{Lu}"),
        ["xdigit"] = ("0-9a-fA-F", "0-9a-fA-F"),
    };

    private int at;

    /// <summary>Reads the expression whose <c>[</c> has just been passed.</summary>
    /// <param name="position">Where reading is; moved past the closing <c>]</c>.</param>
    /// <returns>The .NET set.</returns>
    /// <exception cref="FormatException">diff refuses it.</exception>
    public string Read(ref int position)
    {
        at = position;
        StringBuilder set = new("[");
        if (At('^'))
        {
            set.Append('^');
            at++;
        }

        if (at == pattern.Length)
        {
            throw new FormatException("Invalid regular expression");
        }

        // A ] that comes first is a member.
        do
        {
            ReadMember(set);
        }
        while (!At(']'));

        position = at + 1;
        return set.Append(']').ToString();
    }

    private bool At(char character) => at < pattern.Length && pattern[at] == character;

    private void ReadMember(StringBuilder set)
    {
        if (ReadClass(set))
        {
            return;
        }

        char low = ReadCharacter();
        set.Append(Escaped(low));
        if (StartsRange())
        {
            ReadRangeEnd(set, low);
        }
    }

    // A - that neither ends the expression nor is its last member.
    private bool StartsRange() => At('-') && at + 1 < pattern.Length && pattern[at + 1] != ']';

    private void ReadRangeEnd(StringBuilder set, char low)
    {
        at++;
        char high = StartsWith("[:") ? throw new FormatException("Invalid range end") : ReadCharacter();
        set.Append('-').Append(high >= low ? Escaped(high) : throw new FormatException("Invalid range end"));
    }

    private bool StartsWith(string text) => pattern.AsSpan(at).StartsWith(text);

    private bool ReadClass(StringBuilder set)
    {
        if (!StartsWith("[:"))
        {
            return false;
        }

        string name = ReadDelimited(":]");
        if (!Classes.TryGetValue(name, out (string Ascii, string Wide) members))
        {
            throw new FormatException("Invalid character class name");
        }

        set.Append(utf8 ? members.Wide : members.Ascii);
        return true;
    }

    // One character, which [=c=] and [.c.] also name.
    private char ReadCharacter()
    {
        if (at >= pattern.Length)
        {
            throw Unmatched();
        }

        if (!StartsWith("[=") && !StartsWith("[."))
        {
            return pattern[at++];
        }

        string name = ReadDelimited($"{pattern[at + 1]}]");
        return name.Length == 1 ? name[0] : throw new FormatException("Invalid collation character");
    }

    private string ReadDelimited(string end)
    {
        int close = pattern.IndexOf(end, at + 2, StringComparison.Ordinal);
        if (close < 0)
        {
            throw Unmatched();
        }

        string name = pattern[(at + 2)..close];
        at = close + 2;
        return name;
    }

    private static string Escaped(char character) => string.Create(CultureInfo.InvariantCulture, $"\\u{(int)character:x4}");

    private static FormatException Unmatched() => new("Unmatched [, [^, [:, [., or [=");
}
