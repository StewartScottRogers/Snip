using System.Text;

namespace Snip.Gdu.Report.Json;

/// <summary>
/// Reads one JSON document as gdu 6.0.0's json.Decoder does, with its error messages: an object is a dictionary
/// (the last of duplicate keys wins), an array a list, a number a <see cref="GoJsonNumber"/>, and a string, true,
/// false or null itself. A lone surrogate escape reads as U+FFFD. Arrays and objects may be open inside each other
/// up to <see cref="DeepestNesting"/> deep, as gdu allows.
/// </summary>
public sealed class GoJsonParser
{
    /// <summary>The message for a document that ends before its value does, or is empty.</summary>
    public const string UnexpectedEnd = "unexpected end of JSON input";

    /// <summary>The message for anything but whitespace after the document's value.</summary>
    public const string UnexpectedData = "unexpected data after top level JSON value";

    /// <summary>How many arrays and objects may be open inside each other.</summary>
    public const int DeepestNesting = 10000;

    /// <summary>The message for a document with more arrays and objects open inside each other than <see cref="DeepestNesting"/>.</summary>
    public const string TooDeep = "exceeded max depth";

    private const string SimpleEscapeLetters = "\"\\/bfnrt";

    private const string SimpleEscapeCharacters = "\"\\/\b\f\n\r\t";

    private const string Whitespace = " \t\n\r";

    private static readonly Dictionary<char, (string Word, object? Value)> Literals = new()
    {
        ['t'] = ("true", true),
        ['f'] = ("false", false),
        ['n'] = ("null", null),
    };

    private readonly string _text;

    private int _position;

    private GoJsonParser(string text) => _text = text;

    /// <summary>Reads a whole document.</summary>
    /// <param name="text">The document.</param>
    /// <returns>Its value.</returns>
    /// <exception cref="GoJsonException">The document is not one JSON value; the message is gdu's.</exception>
    public static object? Parse(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        GoJsonParser parser = new(text);
        parser.SkipWhitespace();
        object? value = parser.ParseValue();
        parser.SkipWhitespace();
        return parser._position < text.Length ? throw new GoJsonException(UnexpectedData) : value;
    }

    private static GoJsonException InvalidCharacter(char character, string context) =>
        new($"invalid character {GoQuotedText.QuoteCharacter(character)} {context}");

    private static bool IsDigit(char character) => character is >= '0' and <= '9';

    private char Next() => _position < _text.Length ? _text[_position++] : throw new GoJsonException(UnexpectedEnd);

    private char Peek() => _position < _text.Length ? _text[_position] : throw new GoJsonException(UnexpectedEnd);

    private bool NextIs(char character)
    {
        bool matches = _position < _text.Length && _text[_position] == character;
        _position += matches ? 1 : 0;
        return matches;
    }

    private void SkipWhitespace()
    {
        while (_position < _text.Length && Whitespace.Contains(_text[_position], StringComparison.Ordinal))
        {
            _position++;
        }
    }

    // The arrays and objects still open are kept on the heap, so a deep document cannot use up the stack.
    private object? ParseValue()
    {
        Stack<OpenContainer> open = new();
        object? value;
        do
        {
            while (TryOpen(open, out value))
            {
            }
        }
        while (!AddToHolders(open, ref value));

        return value;
    }

    // Goes into an array or object and to the start of its first value, or else reads a whole value: a scalar, or an array or object that holds nothing.
    private bool TryOpen(Stack<OpenContainer> open, out object? value)
    {
        char first = Peek();
        if (first is not ('[' or '{'))
        {
            value = ParseScalar(first);
            return false;
        }

        OpenContainer container = StartContainer(isObject: first == '{', open.Count);
        value = container.Value;
        if (NextIs(container.End))
        {
            return false;
        }

        ParseKeyIn(container);
        open.Push(container);
        return true;
    }

    private OpenContainer StartContainer(bool isObject, int openAbove)
    {
        _ = openAbove < DeepestNesting ? openAbove : throw new GoJsonException(TooDeep);
        _position++;
        SkipWhitespace();
        return new OpenContainer(isObject);
    }

    // Puts a value in the array or object that holds it. Each one that ends there is itself a value of its holder; when
    // none is left open, the value is the whole document.
    private bool AddToHolders(Stack<OpenContainer> open, ref object? value)
    {
        while (open.TryPeek(out OpenContainer? holder))
        {
            holder.Add(value);
            SkipWhitespace();
            char separator = Next();
            if (separator != holder.End)
            {
                ExpectSeparator(separator, holder.AfterValue);
                ParseKeyIn(holder);
                return false;
            }

            value = open.Pop().Value;
        }

        return true;
    }

    private object? ParseScalar(char first)
    {
        if (first == '"')
        {
            return ParseString();
        }

        if (Literals.TryGetValue(first, out (string Word, object? Value) literal))
        {
            return ParseLiteral(literal.Word, literal.Value);
        }

        return first == '-' || IsDigit(first) ? ParseNumber() : throw InvalidCharacter(first, "looking for beginning of value");
    }

    // An array's values have no key.
    private void ParseKeyIn(OpenContainer container)
    {
        if (!container.IsObject)
        {
            return;
        }

        char quote = Peek();
        container.Key = quote == '"' ? ParseString() : throw InvalidCharacter(quote, "looking for beginning of object key string");
        SkipWhitespace();
        char colon = Next();
        _ = colon == ':' ? colon : throw InvalidCharacter(colon, "after object key");
        SkipWhitespace();
    }

    private void ExpectSeparator(char separator, string context)
    {
        if (separator != ',')
        {
            throw InvalidCharacter(separator, context);
        }

        SkipWhitespace();
    }

    private object? ParseLiteral(string word, object? value)
    {
        _position++;
        foreach (char expected in word.AsSpan(1))
        {
            char actual = Next();
            if (actual != expected)
            {
                throw InvalidCharacter(actual, $"in literal {word} (expecting {GoQuotedText.QuoteCharacter(expected)})");
            }
        }

        return value;
    }

    private GoJsonNumber ParseNumber()
    {
        int start = _position;
        _ = NextIs('-');
        if (ExpectDigit() != '0')
        {
            SkipDigits();
        }

        if (NextIs('.'))
        {
            ExpectDigit();
            SkipDigits();
        }

        if (NextIs('e') || NextIs('E'))
        {
            _ = NextIs('+') || NextIs('-');
            ExpectDigit();
            SkipDigits();
        }

        return new GoJsonNumber(_text[start.._position]);
    }

    private char ExpectDigit()
    {
        char digit = Next();
        return IsDigit(digit) ? digit : throw InvalidCharacter(digit, "in numeric literal");
    }

    private void SkipDigits()
    {
        while (_position < _text.Length && IsDigit(_text[_position]))
        {
            _position++;
        }
    }

    private string ParseString()
    {
        _position++;
        StringBuilder value = new();
        while (true)
        {
            char character = Next();
            if (character == '"')
            {
                return value.ToString();
            }

            AppendStringCharacter(value, character);
        }
    }

    private void AppendStringCharacter(StringBuilder value, char character)
    {
        if (character == '\\')
        {
            AppendEscape(value);
            return;
        }

        value.Append(character < ' ' ? throw InvalidCharacter(character, "in string") : character);
    }

    private void AppendEscape(StringBuilder value)
    {
        int start = _position - 1;
        char letter = Next();
        int simple = SimpleEscapeLetters.IndexOf(letter, StringComparison.Ordinal);
        if (simple >= 0)
        {
            value.Append(SimpleEscapeCharacters[simple]);
            return;
        }

        value.Append(letter == 'u' ? ReadUnicodeEscape(start) : throw InvalidEscape(start));
    }

    private string ReadUnicodeEscape(int start)
    {
        char unit = ReadHexUnit(start);
        if (!char.IsSurrogate(unit))
        {
            return unit.ToString();
        }

        return char.IsHighSurrogate(unit) && TryReadLowSurrogate(out char low) ? string.Concat(unit, low) : "\uFFFD";
    }

    private bool TryReadLowSurrogate(out char low)
    {
        low = '\0';
        bool escaped = _position + 6 <= _text.Length && _text[_position] == '\\' && _text[_position + 1] == 'u';
        bool read = escaped && ushort.TryParse(_text.AsSpan(_position + 2, 4), System.Globalization.NumberStyles.AllowHexSpecifier, null, out ushort code)
            && char.IsLowSurrogate(low = (char)code);
        _position += read ? 6 : 0;
        return read;
    }

    private char ReadHexUnit(int start)
    {
        int code = 0;
        for (int digit = 0; digit < 4; digit++)
        {
            char hex = Next();
            int value = char.IsAsciiHexDigit(hex) ? Convert.ToInt32(hex.ToString(), 16) : throw InvalidUnicodeEscape(start);
            code = (code * 16) + value;
        }

        return (char)code;
    }

    private GoJsonException InvalidEscape(int start) =>
        new($"invalid escape sequence `{_text[start.._position]}` in string");

    private GoJsonException InvalidUnicodeEscape(int start) =>
        new($"invalid escape sequence `{_text[start..Math.Min(start + 6, _text.Length)]}` in string");

    /// <summary>An array or object whose end is not read yet.</summary>
    private sealed class OpenContainer(bool isObject)
    {
        public bool IsObject => isObject;

        /// <summary>Gets the dictionary or list read so far.</summary>
        public object Value { get; } = isObject ? new Dictionary<string, object?>(StringComparer.Ordinal) : new List<object?>();

        public char End => isObject ? '}' : ']';

        public string AfterValue => isObject ? "after object key:value pair" : "after array element";

        /// <summary>Gets or sets the key of the object's next value.</summary>
        public string Key { get; set; } = string.Empty;

        public void Add(object? value)
        {
            if (Value is List<object?> array)
            {
                array.Add(value);
                return;
            }

            ((Dictionary<string, object?>)Value)[Key] = value;
        }
    }
}
