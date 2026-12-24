using System.Globalization;
using System.Text;

namespace Snip.Miller.Dsl.Functions.CollectionsFunctions;

/// <summary>
/// Writes a Miller value as mlr 6.24.0's JSON text, however deeply it nests: single-line (<c>{"a": 1, "b": [1, 2]}</c>)
/// or multi-line with two-space indents, where an array of scalars stays on one line. Keys and scalars have the run's
/// <see cref="MillerRunColours"/>, as in mlr.
/// </summary>
internal static class MillerJsonEncoder
{
    private const string EscapedCharacters = "\\\"\b\f\n\r\t";

    private static readonly string[] Escapes = ["\\\\", "\\\"", "\\b", "\\f", "\\n", "\\r", "\\t"];

    /// <summary>Encodes <paramref name="value"/>.</summary>
    /// <param name="value">The value.</param>
    /// <param name="multiline">Whether to write maps, and arrays holding collections, over several lines.</param>
    /// <returns>The JSON text, or <see langword="null"/> when the value is or holds absent or a funct.</returns>
    /// <exception cref="MillerTextTooLongException">The multi-line text is longer than a .NET string can be.</exception>
    public static string? Encode(MillerValue value, bool multiline)
    {
        if (HasNoJson(value) || CollectionValues.CollectionsWithin(value).Any(nested => CollectionValues.Children(nested.Collection).Any(HasNoJson)))
        {
            return null;
        }

        return multiline && CollectionValues.IsCollection(value) ? MillerValueString.Of(value) : EncodeOnOneLine(value);
    }

    private static bool HasNoJson(MillerValue value) => value.Kind is MillerValueKind.Absent or MillerValueKind.Function;

    private static string EncodeOnOneLine(MillerValue value)
    {
        StringBuilder text = new();
        MillerTextColours? colours = MillerRunColours.Current;
        Stack<OpenCollection> open = new();
        AppendScalarOrStart(text, value, open, colours);
        while (open.TryPeek(out OpenCollection? innermost))
        {
            MillerValue? item = innermost.TakeNext();
            if (item is null)
            {
                text.Append(innermost.IsMap ? '}' : ']');
                open.Pop();
                continue;
            }

            text.Append(innermost.Taken == 1 ? string.Empty : ", ");
            if (innermost.IsMap)
            {
                AppendKey(text, innermost.Key, colours);
            }

            AppendScalarOrStart(text, item, open, colours);
        }

        return text.ToString();
    }

    private static void AppendKey(StringBuilder text, string key, MillerTextColours? colours)
    {
        text.Append(colours?.NameStart);
        AppendString(text, key);
        text.Append(ColourEnd(colours)).Append(": ");
    }

    private static string? ColourEnd(MillerTextColours? colours) => colours is null ? null : MillerTextColours.Reset;

    private static void AppendScalarOrStart(StringBuilder text, MillerValue value, Stack<OpenCollection> open, MillerTextColours? colours)
    {
        if (!CollectionValues.IsCollection(value))
        {
            text.Append(colours?.ValueStart);
            AppendScalar(text, value);
            text.Append(ColourEnd(colours));
            return;
        }

        OpenCollection collection = new(value);
        text.Append(collection.IsMap ? '{' : '[');
        open.Push(collection);
    }

    private static void AppendScalar(StringBuilder text, MillerValue value)
    {
        if (value.Kind is MillerValueKind.Empty or MillerValueKind.String or MillerValueKind.Bytes)
        {
            AppendString(text, value.OutputText);
            return;
        }

        text.Append(value.IsNumeric ? EncodeNumber(value) : value.OutputText);
    }

    private static string EncodeNumber(MillerValue value)
    {
        if (value.Kind == MillerValueKind.Int)
        {
            return MillerNumberFormatter.FormatInt(value.IntValue);
        }

        string text = value.OutputText;
        return MillerJsonDecoder.IsJsonNumber(text) ? text : MillerNumberFormatter.FormatFloat(value.FloatValue);
    }

    /// <summary>Writes a string as Miller does: quoted, with backslash, quote and control characters escaped.</summary>
    private static void AppendString(StringBuilder text, string value)
    {
        text.Append('"');
        foreach (char character in value)
        {
            text.Append(Escape(character));
        }

        text.Append('"');
    }

    private static string Escape(char character)
    {
        int index = EscapedCharacters.IndexOf(character, StringComparison.Ordinal);
        if (index >= 0)
        {
            return Escapes[index];
        }

        return character < ' ' ? "\\u" + ((int)character).ToString("x4", CultureInfo.InvariantCulture) : character.ToString();
    }
}
