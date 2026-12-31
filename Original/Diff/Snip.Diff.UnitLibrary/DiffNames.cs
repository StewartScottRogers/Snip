using System.Text;

namespace Snip.Diff;

/// <summary>
/// Writes file names as the pinned diff does: in a header as a C string when they hold a space, a quote or an unprintable
/// character, and in a message as a shell would read them. What is printable follows the locale: in a UTF-8 one, every character
/// but a control; in any other, ASCII alone.
/// </summary>
/// <param name="readVariable">Reads an environment variable.</param>
internal sealed class DiffNames(Func<string, string?> readVariable)
{
    // The control characters C names, and the letter it names each by.
    private const string NamedControls = "\a\b\t\n\v\f\r";
    private const string NamedEscapes = "abtnvfr";
    private const string ShellSpecial = " !\"$&'()*;<=>?[\\^`|";

    // What a name with a ' may not also hold to be shown in double quotes.
    private const string NotInDoubleQuotes = "!\"#$&()*;<=>?[\\^`{|}~";

    /// <summary>Gets a value indicating whether the locale is a UTF-8 one.</summary>
    public bool IsUtf8Locale => utf8;

    private readonly bool utf8 = IsUtf8(new[] { "LC_ALL", "LC_CTYPE", "LANG" }.Select(readVariable).FirstOrDefault(value => !string.IsNullOrEmpty(value)));

    /// <summary>A name as a unified header shows it.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, quoted where it has to be.</returns>
    public string InHeader(string name) => name.Any(NeedsCQuoting) ? QuoteAsC(name) : name;

    private bool NeedsCQuoting(char character) => character is ' ' or '"' || !IsPrintable(character);

    private string QuoteAsC(string name)
    {
        StringBuilder quoted = new("\"");
        foreach (Rune rune in name.EnumerateRunes())
        {
            string text = rune.ToString();
            quoted.Append(text is "\"" or "\\" ? $"\\{text}" : IsPrintable(text[0]) ? text : Escape(text));
        }

        return quoted.Append('"').ToString();
    }

    /// <summary>A name as a message shows it.</summary>
    /// <param name="name">The name.</param>
    /// <returns>The name, quoted where it has to be.</returns>
    public string InMessage(string name)
    {
        if (name.Length == 0)
        {
            return "''";
        }

        if (!name.All(IsPrintable))
        {
            return QuoteInSegments(name);
        }

        if (!NeedsShellQuoting(name))
        {
            return name;
        }

        return name.Contains('\'', StringComparison.Ordinal) && !name.Any(NotInDoubleQuotes.Contains)
            ? $"\"{name}\""
            : $"'{name.Replace("'", @"'\''", StringComparison.Ordinal)}'";
    }

    /// <summary>A value of an option as a refusal shows it: in quotes, what cannot be printed as C writes it.</summary>
    /// <param name="value">The value.</param>
    /// <returns>The quoted value.</returns>
    public string Quoted(string value)
    {
        StringBuilder quoted = new(utf8 ? "‘" : "'");
        foreach (Rune rune in value.EnumerateRunes())
        {
            quoted.Append(InQuotes(rune.ToString()));
        }

        return quoted.Append(utf8 ? '’' : '\'').ToString();
    }

    // A backslash is escaped, and in any but a UTF-8 locale the quote itself.
    private string InQuotes(string text)
    {
        bool escaped = text == "\\" || (text == "'" && !utf8);
        return escaped ? $"\\{text}" : IsPrintable(text[0]) ? text : Escape(text);
    }

    private static bool NeedsShellQuoting(string name) =>
        "#~".Contains(name[0], StringComparison.Ordinal) || name is "{" or "}" || name.Any(ShellSpecial.Contains);

    // 'a'$'\t''b': printable text in single quotes, and each run of the rest in $'...'.
    private string QuoteInSegments(string name)
    {
        StringBuilder quoted = new("'");
        bool escaping = false;
        foreach (Rune rune in name.EnumerateRunes())
        {
            string text = rune.ToString();
            bool printable = IsPrintable(text[0]);
            if (printable == escaping)
            {
                quoted.Append(printable ? "''" : "'$'");
                escaping = !printable;
            }

            quoted.Append(!printable ? Escape(text) : text == "'" ? @"'\''" : text);
        }

        return quoted.Append('\'').ToString();
    }

    private bool IsPrintable(char character) => !char.IsControl(character) && (utf8 || char.IsAscii(character));

    // C's escape for a control character, and the octal of each byte for any other.
    private static string Escape(string text)
    {
        int named = NamedControls.IndexOf(text[0], StringComparison.Ordinal);
        return named >= 0
            ? $"\\{NamedEscapes[named]}"
            : string.Concat(Encoding.UTF8.GetBytes(text).Select(value => $"\\{Convert.ToString(value, 8).PadLeft(3, '0')}"));
    }

    private static bool IsUtf8(string? locale) =>
        locale is not null && locale.Replace("-", string.Empty, StringComparison.Ordinal).Contains("utf8", StringComparison.OrdinalIgnoreCase);
}
