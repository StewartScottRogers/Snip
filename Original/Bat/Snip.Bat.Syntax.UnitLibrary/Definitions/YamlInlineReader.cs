using System.Globalization;
using System.Text;

namespace Snip.Bat.Syntax.Definitions;

/// <summary>Reads the part of a YAML line after a key or a sequence dash: a plain, single-quoted or
/// double-quoted scalar, or a flow sequence or mapping given as one text (the caller joins a value that spans lines).</summary>
internal sealed class YamlInlineReader
{
    private static readonly Dictionary<char, string> SimpleEscapes = new()
    {
        ['0'] = "\0",
        ['a'] = "\a",
        ['b'] = "\b",
        ['t'] = "\t",
        ['\t'] = "\t",
        ['n'] = "\n",
        ['v'] = "\v",
        ['f'] = "\f",
        ['r'] = "\r",
        ['e'] = "\u001B",
        [' '] = " ",
        ['"'] = "\"",
        ['/'] = "/",
        ['\\'] = "\\",
        ['N'] = "\u0085",
        ['_'] = "\u00A0",
        ['L'] = "\u2028",
        ['P'] = "\u2029",
    };

    private static readonly Dictionary<char, int> HexEscapeLengths = new() { ['x'] = 2, ['u'] = 4, ['U'] = 8 };

    private const string FlowOpenings = "[{";
    private const string Quotes = "'\"";
    private const string FlowEnds = ",]}";
    private const string FlowColonFollowers = " ,]}";

    private readonly string text;
    private readonly int line;
    private int position;
    private int depth;

    private YamlInlineReader(string text, int line)
    {
        this.text = text;
        this.line = line;
    }

    /// <summary>Reads one whole inline value; only a comment may follow it.</summary>
    public static YamlNode Read(string text, int line)
    {
        YamlInlineReader reader = new(text, line);
        YamlNode node = reader.ReadNode(inFlow: false);
        reader.SkipSpaces();
        if (reader.position < text.Length && text[reader.position] != '#')
        {
            throw reader.Error("unexpected text after the value");
        }

        return node;
    }

    /// <summary>Splits a <c>key: value</c> line into its key and the text after the colon.</summary>
    /// <returns><see langword="false"/> when the line is not a mapping entry.</returns>
    public static bool TrySplitKey(string content, int line, out string key, out string rest)
    {
        key = "";
        rest = "";
        if (FlowOpenings.Contains(content[0], StringComparison.Ordinal))
        {
            return false;
        }

        if (Quotes.Contains(content[0], StringComparison.Ordinal))
        {
            return TrySplitQuotedKey(content, line, ref key, ref rest);
        }

        int colon = FindPlainKeyColon(content);
        if (colon < 0)
        {
            return false;
        }

        key = content[..colon].TrimEnd();
        rest = content[(colon + 1)..];
        return true;
    }

    private static bool TrySplitQuotedKey(string content, int line, ref string key, ref string rest)
    {
        YamlInlineReader reader = new(content, line);
        if (!reader.TryReadQuoted(out string quoted))
        {
            return false;
        }

        reader.SkipSpaces();
        if (!reader.TryConsume(':') || !reader.IsAtSeparator())
        {
            return false;
        }

        key = quoted;
        rest = content[reader.position..];
        return true;
    }

    private static int FindPlainKeyColon(string content)
    {
        int comment = content.IndexOf(" #", StringComparison.Ordinal);
        string searched = comment < 0 ? content : content[..comment];
        int colon = searched.IndexOf(": ", StringComparison.Ordinal);
        if (colon >= 0)
        {
            return colon;
        }

        return searched.EndsWith(':') ? searched.Length - 1 : -1;
    }

    private char Peek() => position < text.Length ? text[position] : '\0';

    private YamlNode ReadNode(bool inFlow)
    {
        char first = Peek();
        if (FlowOpenings.Contains(first, StringComparison.Ordinal))
        {
            return ReadFlowCollection(first);
        }

        return Quotes.Contains(first, StringComparison.Ordinal) ? ReadQuoted() : ReadPlain(inFlow);
    }

    private YamlNode ReadFlowCollection(char opening)
    {
        if (++depth > SyntaxDefinitionLimits.DeepestYaml)
        {
            throw Error("the flow collections are nested too deeply");
        }

        YamlNode collection = opening == '[' ? ReadFlowSequence() : ReadFlowMapping();
        depth--;
        return collection;
    }

    private YamlScalar ReadQuoted()
    {
        if (!TryReadQuoted(out string value))
        {
            throw Error("this quoted scalar is not closed");
        }

        return new YamlScalar(value, line);
    }

    private YamlScalar ReadPlain(bool inFlow)
    {
        int start = position;
        while (position < text.Length && !EndsPlain(inFlow))
        {
            position++;
        }

        return new YamlScalar(text[start..position].TrimEnd(), line);
    }

    private bool EndsPlain(bool inFlow)
    {
        if (text.AsSpan(position).StartsWith(" #", StringComparison.Ordinal))
        {
            return true;
        }

        char character = text[position];
        return inFlow && (FlowEnds.Contains(character, StringComparison.Ordinal) || (character == ':' && IsFlowColon()));
    }

    private bool IsFlowColon() => position + 1 >= text.Length || FlowColonFollowers.Contains(text[position + 1], StringComparison.Ordinal);

    private YamlSequence ReadFlowSequence()
    {
        position++;
        List<YamlNode> items = [];
        SkipSpaces();
        while (!TryConsume(']'))
        {
            items.Add(ReadNode(inFlow: true));
            SkipSpaces();
            if (TryConsume(']'))
            {
                break;
            }

            ExpectComma(']');
        }

        return new YamlSequence(items, line);
    }

    private YamlMapping ReadFlowMapping()
    {
        position++;
        List<KeyValuePair<string, YamlNode>> entries = [];
        SkipSpaces();
        while (!TryConsume('}'))
        {
            entries.Add(ReadFlowEntry());
            SkipSpaces();
            if (TryConsume('}'))
            {
                break;
            }

            ExpectComma('}');
        }

        return new YamlMapping(entries, line);
    }

    private KeyValuePair<string, YamlNode> ReadFlowEntry()
    {
        if (ReadNode(inFlow: true) is not YamlScalar key)
        {
            throw Error("a flow mapping key must be a scalar");
        }

        SkipSpaces();
        if (!TryConsume(':'))
        {
            return new(key.Value, new YamlScalar("", line));
        }

        SkipSpaces();
        return new(key.Value, ReadNode(inFlow: true));
    }

    private void ExpectComma(char closer)
    {
        if (!TryConsume(','))
        {
            throw Error($"expected ',' or '{closer}': a flow collection must close");
        }

        SkipSpaces();
    }

    private bool TryReadQuoted(out string value)
        => text[position] == '\'' ? TryReadSingleQuoted(out value) : TryReadDoubleQuoted(out value);

    private bool TryReadSingleQuoted(out string value)
    {
        StringBuilder builder = new();
        position++;
        while (position < text.Length)
        {
            char character = text[position++];
            if (character != '\'')
            {
                builder.Append(character);
                continue;
            }

            if (!TryConsume('\''))
            {
                value = builder.ToString();
                return true;
            }

            builder.Append('\'');
        }

        value = "";
        return false;
    }

    private bool TryReadDoubleQuoted(out string value)
    {
        StringBuilder builder = new();
        position++;
        while (position < text.Length)
        {
            char character = text[position++];
            if (character == '"')
            {
                value = builder.ToString();
                return true;
            }

            builder.Append(character == '\\' ? ReadEscape() : character.ToString());
        }

        value = "";
        return false;
    }

    private string ReadEscape()
    {
        if (position >= text.Length)
        {
            throw Error("a double-quoted scalar ends in a lone backslash");
        }

        char code = text[position++];
        if (SimpleEscapes.TryGetValue(code, out string? simple))
        {
            return simple;
        }

        return ReadHexEscape(code);
    }

    private string ReadHexEscape(char code)
    {
        bool known = HexEscapeLengths.TryGetValue(code, out int length);
        if (!known || position + length > text.Length
            || !int.TryParse(text.AsSpan(position, length), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out int codePoint)
            || !Rune.IsValid(codePoint))
        {
            throw Error($"unknown escape '\\{code}' in a double-quoted scalar");
        }

        position += length;
        return char.ConvertFromUtf32(codePoint);
    }

    private bool TryConsume(char expected)
    {
        if (position < text.Length && text[position] == expected)
        {
            position++;
            return true;
        }

        return false;
    }

    private bool IsAtSeparator() => position >= text.Length || text[position] == ' ';

    private void SkipSpaces()
    {
        while (position < text.Length && text[position] is ' ' or '\t')
        {
            position++;
        }
    }

    private SyntaxDefinitionException Error(string problem) => new(line, problem);
}
