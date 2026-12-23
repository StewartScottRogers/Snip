using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>
/// Reads JSON text into a Miller value as mlr 6.24.0's <c>json_parse</c> does (Go's streaming decoder): the
/// first JSON value is read and anything after it is ignored (<c>"1 2"</c> gives 1, <c>"0x1F"</c> gives 0);
/// numbers are inferred as Miller infers field text, <c>-S</c>, <c>-A</c> and <c>-O</c> included, strings are never inferred, and <c>null</c> is JSON null.
/// </summary>
internal sealed class MillerJsonDecoder
{
    private const string Whitespace = " \t\n\r";
    private const string WordStarts = "tfn";
    private const string EscapeLetters = "\"\\/bfnrt";
    private const string EscapedCharacters = "\"\\/\b\f\n\r\t";

    private static readonly string[] Words = ["true", "false", "null"];
    private static readonly MillerValue[] WordValues = [MillerValue.True, MillerValue.False, MillerValue.Null];

    private readonly string text;
    private readonly Func<string, MillerValue> inferNumber;
    private int position;

    private MillerJsonDecoder(string text, Func<string, MillerValue> inferNumber)
    {
        this.text = text;
        this.inferNumber = inferNumber;
    }

    /// <summary>Decodes the first JSON value in <paramref name="text"/>.</summary>
    /// <param name="text">The JSON text.</param>
    /// <param name="inferNumber">How a number's text becomes a value.</param>
    /// <returns>The value, or <see cref="MillerValue.Error"/> when the text does not start with a whole JSON value.</returns>
    public static MillerValue Decode(string text, Func<string, MillerValue> inferNumber) => new MillerJsonDecoder(text, inferNumber).ReadValue() ?? MillerValue.Error;

    /// <summary>Tells whether <paramref name="text"/> is exactly one JSON number.</summary>
    /// <param name="text">The text.</param>
    /// <returns><see langword="true"/> when the whole text is a JSON number.</returns>
    public static bool IsJsonNumber(string text)
    {
        MillerJsonDecoder decoder = new(text, MillerValue.InferFromText);
        return decoder.ReadNumber() is not null && decoder.position == text.Length;
    }

    /// <summary>Reads one value, however deeply it nests: the collections still open are on the heap, not the call stack.</summary>
    private MillerValue? ReadValue()
    {
        Stack<PartlyReadCollection> open = new();
        while (this.TryReadScalarOrStart(open, out MillerValue? value))
        {
            while (value is not null)
            {
                if (!open.TryPeek(out PartlyReadCollection? innermost))
                {
                    return value;
                }

                innermost.Add(value);
                if (!this.TryReadAfterItem(open, out value))
                {
                    return null;
                }
            }
        }

        return null;
    }

    /// <summary>Reads a scalar, an empty collection, or the start of a collection up to its first value.</summary>
    /// <param name="open">The collections still open, which a started one joins.</param>
    /// <param name="value">The whole value read, or <see langword="null"/> when a collection was started.</param>
    /// <returns><see langword="false"/> when the text is not JSON.</returns>
    private bool TryReadScalarOrStart(Stack<PartlyReadCollection> open, out MillerValue? value)
    {
        this.SkipWhitespace();
        value = null;
        if (this.position == this.text.Length)
        {
            return false;
        }

        char first = this.text[this.position];
        if (first is '{' or '[')
        {
            return this.TryReadStart(open, new PartlyReadCollection(first == '{'), out value);
        }

        value = first == '"' ? this.ReadStringValue() : this.ReadWordOrNumber(first);
        return value is not null;
    }

    /// <summary>Reads a collection's opening bracket, and then its end when it is empty, or an object's first key.</summary>
    private bool TryReadStart(Stack<PartlyReadCollection> open, PartlyReadCollection collection, out MillerValue? empty)
    {
        this.position++;
        empty = this.AcceptAfterWhitespace(collection.Closing) ? collection.ToValue() : null;
        if (empty is not null)
        {
            return true;
        }

        open.Push(collection);
        return this.TryReadKey(collection);
    }

    /// <summary>Reads what follows an item of the innermost collection: a comma, and a key in an object, or the collection's end.</summary>
    /// <param name="open">The collections still open, which an ended one leaves.</param>
    /// <param name="ended">The collection that ended, or <see langword="null"/> when another item follows.</param>
    /// <returns><see langword="false"/> when the text is not JSON.</returns>
    private bool TryReadAfterItem(Stack<PartlyReadCollection> open, out MillerValue? ended)
    {
        ended = null;
        PartlyReadCollection innermost = open.Peek();
        if (this.AcceptAfterWhitespace(','))
        {
            return this.TryReadKey(innermost);
        }

        if (!this.Accept(innermost.Closing))
        {
            return false;
        }

        ended = open.Pop().ToValue();
        return true;
    }

    /// <summary>Reads an object's next key and the colon after it; an array has none to read.</summary>
    private bool TryReadKey(PartlyReadCollection collection)
    {
        if (!collection.IsObject)
        {
            return true;
        }

        this.SkipWhitespace();
        string? key = this.Peek('"') ? this.ReadString() : null;
        if (key is null)
        {
            return false;
        }

        collection.Key = key;
        return this.AcceptAfterWhitespace(':');
    }

    private MillerValue? ReadStringValue()
    {
        string? value = this.ReadString();
        return value is null ? null : MillerValue.FromString(value);
    }

    private MillerValue? ReadWordOrNumber(char first)
    {
        int index = WordStarts.IndexOf(first, StringComparison.Ordinal);
        return index < 0 ? this.ReadNumber() : this.ReadWord(Words[index], WordValues[index]);
    }

    private string? ReadString()
    {
        this.position++;
        StringBuilder value = new();
        while (this.position < this.text.Length)
        {
            char character = this.text[this.position++];
            if (character == '"')
            {
                return value.ToString();
            }

            if (!this.TryAppendCharacter(value, character))
            {
                return null;
            }
        }

        return null;
    }

    private bool TryAppendCharacter(StringBuilder value, char character)
    {
        if (character < ' ')
        {
            return false;
        }

        if (character == '\\')
        {
            return this.TryReadEscape(value);
        }

        value.Append(character);
        return true;
    }

    private bool TryReadEscape(StringBuilder value)
    {
        if (this.position >= this.text.Length)
        {
            return false;
        }

        char escape = this.text[this.position++];
        int index = EscapeLetters.IndexOf(escape, StringComparison.Ordinal);
        if (index >= 0)
        {
            value.Append(EscapedCharacters[index]);
            return true;
        }

        return escape == 'u' && this.TryReadHexEscape(value);
    }

    private bool TryReadHexEscape(StringBuilder value)
    {
        if (this.position + 4 > this.text.Length
            || !ushort.TryParse(this.text.AsSpan(this.position, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
        {
            return false;
        }

        this.position += 4;
        value.Append((char)code);
        return true;
    }

    private MillerValue? ReadWord(string word, MillerValue value)
    {
        if (string.CompareOrdinal(this.text, this.position, word, 0, word.Length) != 0)
        {
            return null;
        }

        this.position += word.Length;
        return value;
    }

    private MillerValue? ReadNumber()
    {
        int start = this.position;
        this.Accept('-');
        if (!this.ReadIntegerPart() || (this.Accept('.') && !this.ReadDigits()) || !this.ReadExponent())
        {
            return null;
        }

        return this.inferNumber(this.text[start..this.position]);
    }

    private bool ReadIntegerPart() => this.Accept('0') || this.ReadDigits();

    private bool ReadExponent()
    {
        if (!this.Accept('e') && !this.Accept('E'))
        {
            return true;
        }

        _ = this.Accept('+') || this.Accept('-');
        return this.ReadDigits();
    }

    private bool ReadDigits()
    {
        int start = this.position;
        while (this.position < this.text.Length && char.IsAsciiDigit(this.text[this.position]))
        {
            this.position++;
        }

        return this.position > start;
    }

    private bool AcceptAfterWhitespace(char wanted)
    {
        this.SkipWhitespace();
        return this.Accept(wanted);
    }

    private bool Accept(char wanted)
    {
        if (!this.Peek(wanted))
        {
            return false;
        }

        this.position++;
        return true;
    }

    private bool Peek(char wanted) => this.position < this.text.Length && this.text[this.position] == wanted;

    private void SkipWhitespace()
    {
        while (this.position < this.text.Length && Whitespace.Contains(this.text[this.position], StringComparison.Ordinal))
        {
            this.position++;
        }
    }
}
