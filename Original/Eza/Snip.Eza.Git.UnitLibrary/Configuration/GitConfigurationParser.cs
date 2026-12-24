using System.Text;

namespace Snip.Eza.Git.Configuration;

/// <summary>
/// Parses the text of a git configuration file: <c>[section "subsection"]</c> headings, <c>name = value</c> lines, <c>#</c>
/// and <c>;</c> comments, quotes, escapes, and a backslash that joins a line to the next.
/// </summary>
/// <param name="text">The file's text.</param>
internal sealed class GitConfigurationParser(string text)
{
    private const char End = '\0';
    private const string LineEnds = "\n#;";
    private const string EscapedCharacters = "\n\\\"ntb";
    private static readonly string[] EscapeMeanings = [string.Empty, "\\", "\"", "\n", "\t", "\b"];
    private readonly List<GitConfigurationEntry> entries = [];
    private string section = string.Empty;
    private string subsection = string.Empty;
    private int position;

    /// <summary>Parses the whole text.</summary>
    /// <param name="text">The file's text.</param>
    /// <returns>The settings, in order.</returns>
    /// <exception cref="InvalidDataException">The text is not a git configuration file.</exception>
    public static IReadOnlyList<GitConfigurationEntry> Parse(string text)
    {
        GitConfigurationParser parser = new(text.TrimStart('\uFEFF').Replace("\r\n", "\n", StringComparison.Ordinal));
        while (parser.SkipBlanks())
        {
            parser.ReadItem();
        }

        return parser.entries;
    }

    private static bool IsNameCharacter(char character) => char.IsAsciiLetterOrDigit(character) || character == '-';

    private static bool IsBlank(char character) => character is ' ' or '\t' or '\r' or '\f' or '\v';

    private static InvalidDataException Malformed() => new("The git configuration is malformed.");

    private char Peek() => position < text.Length ? text[position] : End;

    private bool SkipBlanks()
    {
        while (position < text.Length && (IsBlank(text[position]) || text[position] == '\n'))
        {
            position++;
        }

        return position < text.Length;
    }

    private void SkipSpaces()
    {
        while (IsBlank(Peek()))
        {
            position++;
        }
    }

    private void ReadItem()
    {
        switch (Peek())
        {
            case '#' or ';':
                SkipLine();
                break;
            case '[':
                ReadHeading();
                break;
            default:
                ReadSetting();
                break;
        }
    }

    private void SkipLine()
    {
        int lineFeed = text.IndexOf('\n', position);
        position = lineFeed < 0 ? text.Length : lineFeed;
    }

    private void ReadHeading()
    {
        position++;
        string[] names = ReadWhile(character => IsNameCharacter(character) || character == '.').ToLowerInvariant().Split('.', 2);
        section = names[0];
        subsection = names.ElementAtOrDefault(1) ?? string.Empty;
        SkipSpaces();
        subsection = Peek() == '"' ? ReadQuotedSubsection() : subsection;
        if (section.Length == 0 || Peek() != ']')
        {
            throw Malformed();
        }

        position++;
    }

    private string ReadQuotedSubsection()
    {
        StringBuilder name = new();
        for (position++; Peek() != '"'; position++)
        {
            if (Peek() == '\\')
            {
                position++;
            }

            if (Peek() is End or '\n')
            {
                throw Malformed();
            }

            name.Append(Peek());
        }

        position++;
        return name.ToString();
    }

    private string ReadWhile(Func<char, bool> belongs)
    {
        int start = position;
        while (belongs(Peek()))
        {
            position++;
        }

        return text[start..position];
    }

    private void ReadSetting()
    {
        string name = ReadWhile(IsNameCharacter).ToLowerInvariant();
        SkipSpaces();
        if (section.Length == 0 || name.Length == 0 || !char.IsAsciiLetter(name[0]))
        {
            throw Malformed();
        }

        entries.Add(new GitConfigurationEntry(section, subsection, name, ReadValueAfterName()));
    }

    private string? ReadValueAfterName()
    {
        if (Peek() == '=')
        {
            position++;
            SkipSpaces();
            return ReadValue();
        }

        if (position < text.Length && !LineEnds.Contains(Peek(), StringComparison.Ordinal))
        {
            throw Malformed();
        }

        SkipLine();
        return null;
    }

    private bool IsInValue(bool quoted) =>
        position < text.Length && !(quoted ? "\n" : LineEnds).Contains(Peek(), StringComparison.Ordinal);

    private string ReadValue()
    {
        StringBuilder value = new();
        int lengthWithoutTrailingSpaces = 0;
        bool quoted = false;
        while (IsInValue(quoted))
        {
            char character = text[position++];
            bool isQuote = character == '"';
            quoted ^= isQuote;
            value.Append(isQuote ? string.Empty : ReadCharacter(character));
            if (quoted || isQuote || !IsBlank(character))
            {
                lengthWithoutTrailingSpaces = value.Length;
            }
        }

        SkipLine();
        return quoted ? throw Malformed() : value.ToString(0, lengthWithoutTrailingSpaces);
    }

    private string ReadCharacter(char character) => character == '\\' ? ReadEscape() : character.ToString();

    private string ReadEscape()
    {
        int escape = EscapedCharacters.IndexOf(Peek(), StringComparison.Ordinal);
        position++;
        return escape < 0 ? throw Malformed() : EscapeMeanings[escape];
    }
}
