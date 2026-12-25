using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Json;

/// <summary>One value to and from JSON text, as the verbs <c>json-parse</c> and <c>json-stringify</c> of mlr 6.24.0 do, however deeply it nests.</summary>
public static class JsonText
{
    /// <summary>Reads the JSON value a text starts with. What follows it is ignored: <c>1 2</c> gives 1, and <c>0x1F</c> gives 0.</summary>
    /// <param name="text">The text.</param>
    /// <param name="inferNumber">How a number's text becomes a value, which mlr's flags such as <c>-S</c> decide.</param>
    /// <returns>The value, or <see langword="null"/> when the text does not start with a whole JSON value.</returns>
    public static MillerValue? Parse(string text, Func<string, MillerValue> inferNumber)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(inferNumber);
        using StringReader reader = new(text);
        try
        {
            return new JsonValueParser(reader, inferNumber).ParseValue();
        }
        catch (MillerFormatException)
        {
            return null;
        }
    }

    /// <summary>Writes a value as JSON, with the colours of the run (<see cref="MillerRunColours"/>), as mlr does also for text that becomes a field's value.</summary>
    /// <param name="value">The value.</param>
    /// <param name="multiLine">Whether a map, or an array that holds a map or an array, spans lines.</param>
    /// <returns>The text, without a line feed after it.</returns>
    /// <exception cref="MillerAbsentTextException">The value is or holds an absent.</exception>
    public static string Write(MillerValue value, bool multiLine)
    {
        ArgumentNullException.ThrowIfNull(value);
        using StringWriter text = new();
        new JsonValueWriter(quoteAll: false, FieldTextStyle.AwayFromTheTerminal).WriteValue(value, multiLine, text);
        return text.ToString();
    }
}
