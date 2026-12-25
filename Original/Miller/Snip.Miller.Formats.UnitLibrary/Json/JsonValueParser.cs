using System.Text;
using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>
/// Parses JSON values from text one character at a time, with mlr 6.24.0's messages for broken input: an end of
/// input between values is <c>mlr: JSON parser: unexpected premature EOF</c>, one inside a string, literal or
/// number is <c>mlr: unexpected EOF</c>, and a wrong character is named as Go's JSON scanner names it.
/// </summary>
internal sealed class JsonValueParser
{
    private const string PrematureEndMessage = "mlr: JSON parser: unexpected premature EOF";
    private const string EndInsideTokenMessage = "mlr: unexpected EOF";

    private const string NamedQuoteCharacters = "'\\\a\b\f\n\r\t\v";
    private const string EscapeLetters = "\"\\/bfnrt";
    private const string EscapedCharacters = "\"\\/\b\f\n\r\t";

    private static readonly string[] NamedQuotes = [@"\'", @"\\", @"\a", @"\b", @"\f", @"\n", @"\r", @"\t", @"\v"];
    private static readonly string[] LiteralWords = ["true", "false", "null"];
    private static readonly MillerValue[] LiteralValues = [MillerValue.True, MillerValue.False, JsonNull.Value];

    private readonly TextReader input;
    private readonly Func<string, MillerValue> inferNumber;

    /// <summary>Initializes a new instance of the <see cref="JsonValueParser"/> class.</summary>
    /// <param name="input">The text to parse.</param>
    /// <param name="inferNumber">How a number's text becomes a value, or <see langword="null"/> for <see cref="MillerValue.InferFromText(string)"/>.</param>
    public JsonValueParser(TextReader input, Func<string, MillerValue>? inferNumber = null)
    {
        this.input = input;
        this.inferNumber = inferNumber ?? MillerValue.InferFromText;
    }

    /// <summary>Gets the most characters a string or a number may hold.</summary>
    public int LongestText { get; init; } = RecordTextLimit.LongestText;

    /// <summary>Skips spaces, tabs, carriage returns and line feeds.</summary>
    /// <returns>The next character, not consumed, or -1 at the end of the input.</returns>
    public int SkipWhitespace()
    {
        int character;
        while ((character = this.input.Peek()) is ' ' or '\t' or '\n' or '\r')
        {
            this.input.Read();
        }

        return character;
    }

    /// <summary>Parses one value after any whitespace, however deeply it nests: the collections still open are on the heap, not the call stack.</summary>
    /// <returns>The value: a map, an array, a string, an inferred number, a boolean or <see cref="JsonNull.Value"/>.</returns>
    /// <exception cref="MillerFormatException">The text is not a JSON value.</exception>
    public MillerValue ParseValue()
    {
        Stack<JsonOpenCollection> open = new();
        while (true)
        {
            int first = this.SkipWhitespace();
            MillerValue? value = first is '{' or '[' ? this.Open(open, first == '{') : this.ParseScalar(first);
            while (value is not null)
            {
                if (open.Count == 0)
                {
                    return value;
                }

                value = this.AddToInnermost(open, value);
            }
        }
    }

    /// <summary>Tells whether text is a number exactly as JSON writes one, such as <c>-1.50e3</c> but not <c>0x1F</c>, <c>.5</c> or <c>+3</c>.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the whole text is one JSON number.</returns>
    internal static bool IsNumber(string text)
    {
        // ParseValue passes over white space, which a number padded to a width starts with.
        if (char.IsWhiteSpace(text.FirstOrDefault()))
        {
            return false;
        }

        using StringReader reader = new(text);
        JsonValueParser parser = new(reader);
        try
        {
            return parser.ParseValue().IsNumeric && reader.Peek() == -1;
        }
        catch (MillerFormatException)
        {
            return false;
        }
    }

    /// <summary>Names a character as Go's JSON scanner does in its messages: the first byte of the character, quoted the way Go's <c>quoteChar</c> quotes it.</summary>
    /// <param name="character">The character.</param>
    /// <returns>The quoted character, such as <c>'x'</c>, <c>'\t'</c> or <c>'\x01'</c>.</returns>
    internal static string QuoteCharacter(int character)
    {
        int firstByte = MillerTextEncoding.IsLoneByte((char)character) ? (byte)character : FirstUtf8Byte(character);
        int named = NamedQuoteCharacters.IndexOf((char)firstByte);
        string quoted = named >= 0 ? NamedQuotes[named]
            : firstByte < 0x20 || firstByte == 0x7F ? $"\\x{firstByte:x2}"
            : ((char)firstByte).ToString();
        return "'" + quoted + "'";
    }

    private static int FirstUtf8Byte(int character) => character switch
    {
        < 0x80 => character,
        < 0x800 => 0xC0 | (character >> 6),
        >= 0xD800 and < 0xDC00 => 0xF0 | ((0x10000 + ((character - 0xD800) << 10)) >> 18),
        _ => 0xE0 | (character >> 12),
    };

    private static MillerFormatException Unexpected(int character, string? context) =>
        character == -1 ? new MillerFormatException(PrematureEndMessage) : Invalid(character, context);

    private static MillerFormatException Invalid(int character, string? context) =>
        new("mlr: invalid character " + QuoteCharacter(character) + (context is null ? string.Empty : " " + context));

    private static bool IsDigit(int character) => character is >= '0' and <= '9';

    private MillerValue ParseScalar(int first)
    {
        if (first == '-' || IsDigit(first))
        {
            return this.ParseNumber();
        }

        return first == '"' ? MillerValue.FromString(this.ParseString()) : this.ParseLiteral(first);
    }

    /// <summary>Reads the start of an object or an array, up to its first value.</summary>
    /// <returns>The empty collection when it ends at once; otherwise <see langword="null"/>, with the collection on <paramref name="open"/>.</returns>
    private MillerValue? Open(Stack<JsonOpenCollection> open, bool isObject)
    {
        this.input.Read();
        JsonOpenCollection collection = new(isObject);
        if (this.SkipWhitespace() == collection.Closing)
        {
            this.input.Read();
            return collection.ToValue();
        }

        if (isObject)
        {
            this.ParseKey(collection, null);
        }

        open.Push(collection);
        return null;
    }

    /// <summary>Adds a value to the innermost open collection and reads what follows it: a comma, and a key in an object, or the end.</summary>
    /// <returns>The collection when it ended, taken off <paramref name="open"/>; otherwise <see langword="null"/>.</returns>
    private MillerValue? AddToInnermost(Stack<JsonOpenCollection> open, MillerValue value)
    {
        JsonOpenCollection collection = open.Peek();
        collection.Add(value);
        int character = this.SkipWhitespace();
        this.input.Read();
        if (character == collection.Closing)
        {
            return open.Pop().ToValue();
        }

        if (character != ',')
        {
            throw Unexpected(character, collection.IsObject ? "after object key:value pair" : "after array element");
        }

        if (collection.IsObject)
        {
            this.ParseKey(collection, "looking for beginning of object key string");
        }

        return null;
    }

    private void ParseKey(JsonOpenCollection collection, string? contextWhenNotAString)
    {
        int character = this.SkipWhitespace();
        if (character != '"')
        {
            throw Unexpected(character, contextWhenNotAString);
        }

        collection.Key = this.ParseString();
        this.Expect(':', "after object key");
    }

    private void Expect(char wanted, string context)
    {
        int character = this.SkipWhitespace();
        if (character != wanted)
        {
            throw Unexpected(character, context);
        }

        this.input.Read();
    }

    private int ReadInsideToken()
    {
        int character = this.input.Read();
        return character == -1 ? throw new MillerFormatException(EndInsideTokenMessage) : character;
    }

    private string ParseString()
    {
        this.input.Read();
        StringBuilder text = new();
        int character;
        char unitBefore = '\0';
        while ((character = this.ReadInsideToken()) != '"')
        {
            if (character == '\\')
            {
                this.Append(text, this.ParseEscape());
                unitBefore = '\0';
            }
            else if (character < 0x20)
            {
                throw Invalid(character, "in string literal");
            }
            else
            {
                // As Go's decoder, a byte that is not UTF-8 is U+FFFD. It must not become the second half of an escaped pair.
                char unit = (char)character;
                this.Append(text, MillerTextEncoding.IsLoneByte(unit) && !char.IsHighSurrogate(unitBefore) ? '\uFFFD' : unit);
                unitBefore = unit;
            }
        }

        return ReplaceLoneSurrogates(text);
    }

    private char ParseEscape()
    {
        int character = this.ReadInsideToken();
        if (character == 'u')
        {
            return this.ParseHexEscape();
        }

        int letter = EscapeLetters.IndexOf((char)character);
        return letter >= 0 ? EscapedCharacters[letter] : throw Invalid(character, "in string escape code");
    }

    private char ParseHexEscape()
    {
        int value = 0;
        for (int count = 0; count < 4; count++)
        {
            int character = this.ReadInsideToken();
            if (!char.IsAsciiHexDigit((char)character))
            {
                throw Invalid(character, "in \\u hexadecimal character escape");
            }

            value = (value << 4) | Convert.ToInt32(((char)character).ToString(), 16);
        }

        return (char)value;
    }

    private static string ReplaceLoneSurrogates(StringBuilder text)
    {
        // A builder finds each character by walking its blocks, which takes too long in a long text.
        char[] characters = new char[text.Length];
        text.CopyTo(0, characters, text.Length);
        for (int index = 0; index < characters.Length; index++)
        {
            if (char.IsHighSurrogate(characters[index]) && index + 1 < characters.Length && char.IsLowSurrogate(characters[index + 1]))
            {
                index++;
            }
            else if (char.IsSurrogate(characters[index]))
            {
                characters[index] = '\uFFFD';
            }
        }

        return new string(characters);
    }

    private MillerValue ParseLiteral(int first)
    {
        int literal = Array.FindIndex(LiteralWords, word => word[0] == first);
        if (literal < 0)
        {
            throw Unexpected(first, "looking for beginning of value");
        }

        string word = LiteralWords[literal];
        this.input.Read();
        for (int index = 1; index < word.Length; index++)
        {
            int character = this.ReadInsideToken();
            if (character != word[index])
            {
                throw Invalid(character, $"in literal {word} (expecting '{word[index]}')");
            }
        }

        return LiteralValues[literal];
    }

    private MillerValue ParseNumber()
    {
        StringBuilder text = new();
        if (this.TryAppend(text, "-"))
        {
            this.RequireDigit("in numeric literal");
        }

        if (this.input.Peek() == '0')
        {
            text.Append((char)this.input.Read());
        }
        else
        {
            this.AppendDigits(text);
        }

        this.AppendFraction(text);
        this.AppendExponent(text);
        return this.inferNumber(text.ToString());
    }

    private void AppendFraction(StringBuilder text)
    {
        if (this.TryAppend(text, "."))
        {
            this.RequireDigit("after decimal point in numeric literal");
            this.AppendDigits(text);
        }
    }

    private void AppendExponent(StringBuilder text)
    {
        if (this.TryAppend(text, "eE"))
        {
            this.TryAppend(text, "+-");
            this.RequireDigit("in exponent of numeric literal");
            this.AppendDigits(text);
        }
    }

    private bool TryAppend(StringBuilder text, string wanted)
    {
        int character = this.input.Peek();
        if (character == -1 || !wanted.Contains((char)character, StringComparison.Ordinal))
        {
            return false;
        }

        this.Append(text, (char)this.input.Read());
        return true;
    }

    private void RequireDigit(string context)
    {
        int character = this.input.Peek();
        if (character == -1)
        {
            throw new MillerFormatException(EndInsideTokenMessage);
        }

        if (!IsDigit(character))
        {
            throw Invalid(character, context);
        }
    }

    private void AppendDigits(StringBuilder text)
    {
        while (IsDigit(this.input.Peek()))
        {
            this.Append(text, (char)this.input.Read());
        }
    }

    private void Append(StringBuilder text, char character) => RecordTextLimit.CheckRoom(text, 1, this.LongestText).Append(character);
}
