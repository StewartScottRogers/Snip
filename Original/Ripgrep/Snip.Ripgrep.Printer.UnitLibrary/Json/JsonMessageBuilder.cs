using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace Snip.Ripgrep.Printer.Json;

/// <summary>
/// Builds the bytes of one ripgrep <c>--json</c> message the way serde_json writes them: no spaces,
/// UTF-8 text written raw, and only the quote, the backslash and control characters escaped.
/// </summary>
internal sealed class JsonMessageBuilder
{
    private static readonly string?[] Escapes = BuildEscapes();

    private readonly MemoryStream buffer = new();

    /// <summary>Appends ASCII JSON syntax (keys, braces, literals) as it is.</summary>
    /// <param name="syntax">The syntax to append.</param>
    /// <returns>This builder.</returns>
    public JsonMessageBuilder Raw(string syntax)
    {
        buffer.Write(Encoding.ASCII.GetBytes(syntax));
        return this;
    }

    /// <summary>Appends an integer in invariant decimal form.</summary>
    /// <param name="value">The integer.</param>
    /// <returns>This builder.</returns>
    public JsonMessageBuilder Number(long value) => Raw(value.ToString(CultureInfo.InvariantCulture));

    /// <summary>Appends an integer in invariant decimal form, or <c>null</c> when there is none.</summary>
    /// <param name="value">The integer, or <see langword="null"/>.</param>
    /// <returns>This builder.</returns>
    public JsonMessageBuilder NumberOrNull(long? value) => value is long number ? Number(number) : Raw("null");

    /// <summary>
    /// Appends ripgrep's arbitrary data object: <c>{"text":"..."}</c> when <paramref name="bytes"/>
    /// is valid UTF-8, otherwise <c>{"bytes":"..."}</c> holding them in standard base64.
    /// </summary>
    /// <param name="bytes">The bytes of a path, a line or a match.</param>
    /// <returns>This builder.</returns>
    public JsonMessageBuilder Data(ReadOnlySpan<byte> bytes)
    {
        if (Utf8.IsValid(bytes))
        {
            Raw("{\"text\":");
            String(bytes);
        }
        else
        {
            Raw("{\"bytes\":\"").Raw(Convert.ToBase64String(bytes)).Raw("\"");
        }

        return Raw("}");
    }

    /// <summary>
    /// Appends ripgrep's duration object for <paramref name="elapsed"/>: whole seconds, the
    /// nanoseconds past them, and a human form in seconds to six places.
    /// </summary>
    /// <param name="elapsed">The duration.</param>
    /// <param name="sortedKeys">
    /// <see langword="true"/> for the summary message, whose keys serde_json sorts
    /// (<c>human</c>, <c>nanos</c>, <c>secs</c>); <see langword="false"/> for an <c>end</c> message,
    /// which keeps declaration order (<c>secs</c>, <c>nanos</c>, <c>human</c>).
    /// </param>
    /// <returns>This builder.</returns>
    public JsonMessageBuilder Duration(TimeSpan elapsed, bool sortedKeys)
    {
        long seconds = elapsed.Ticks / TimeSpan.TicksPerSecond;
        long nanoseconds = elapsed.Ticks % TimeSpan.TicksPerSecond * TimeSpan.NanosecondsPerTick;
        string human = string.Create(CultureInfo.InvariantCulture, $"\"{elapsed.TotalSeconds:F6}s\"");
        return sortedKeys
            ? Raw("{\"human\":").Raw(human).Raw(",\"nanos\":").Number(nanoseconds).Raw(",\"secs\":").Number(seconds).Raw("}")
            : Raw("{\"secs\":").Number(seconds).Raw(",\"nanos\":").Number(nanoseconds).Raw(",\"human\":").Raw(human).Raw("}");
    }

    /// <summary>Ends the message with a line feed and returns its bytes.</summary>
    /// <returns>The message's bytes.</returns>
    public byte[] ToLine()
    {
        buffer.WriteByte((byte)'\n');
        return buffer.ToArray();
    }

    private void String(ReadOnlySpan<byte> utf8)
    {
        buffer.WriteByte((byte)'"');
        foreach (byte value in utf8)
        {
            WriteEscaped(value);
        }

        buffer.WriteByte((byte)'"');
    }

    private void WriteEscaped(byte value)
    {
        string? escape = value < Escapes.Length ? Escapes[value] : null;
        if (escape is null)
        {
            buffer.WriteByte(value);
        }
        else
        {
            Raw(escape);
        }
    }

    private static string?[] BuildEscapes()
    {
        string?[] escapes = new string?[(byte)'\\' + 1];
        for (int value = 0; value < 0x20; value++)
        {
            escapes[value] = string.Create(CultureInfo.InvariantCulture, $"\\u{value:x4}");
        }

        escapes['\b'] = "\\b";
        escapes['\f'] = "\\f";
        escapes['\n'] = "\\n";
        escapes['\r'] = "\\r";
        escapes['\t'] = "\\t";
        escapes['"'] = "\\\"";
        escapes['\\'] = "\\\\";
        return escapes;
    }
}
