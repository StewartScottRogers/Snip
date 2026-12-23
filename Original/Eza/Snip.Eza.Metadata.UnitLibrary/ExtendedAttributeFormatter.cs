using System.Globalization;
using System.Text;
using System.Text.Unicode;

namespace Snip.Eza.Metadata;

/// <summary>
/// Writes the text eza 0.23.5 prints for one extended attribute under <c>-@</c>, as measured on Linux:
/// <c>user.a: "text"</c> for UTF-8 (the null characters at its end left out), <c>&lt;empty&gt;</c> for no bytes,
/// <c>[ff, 00]</c> for up to 16 bytes that are not UTF-8 and <c>&lt;length 17&gt;</c> for more.
/// </summary>
public static class ExtendedAttributeFormatter
{
    private const int LongestListedValue = 16;

    /// <summary>Writes the attribute.</summary>
    /// <param name="attribute">The attribute.</param>
    /// <returns>The name, a colon, a space and the value.</returns>
    public static string Format(ExtendedAttribute attribute)
    {
        ArgumentNullException.ThrowIfNull(attribute);
        return attribute.Name + ": " + FormatValue(attribute.Value.Span);
    }

    private static string FormatValue(ReadOnlySpan<byte> value)
    {
        if (value.IsEmpty)
        {
            return "<empty>";
        }

        if (Utf8.IsValid(value))
        {
            return RustDebugText.Quote(Encoding.UTF8.GetString(value).TrimEnd('\0'));
        }

        return value.Length <= LongestListedValue
            ? "[" + string.Join(", ", value.ToArray().Select(item => item.ToString("x2", CultureInfo.InvariantCulture))) + "]"
            : string.Create(CultureInfo.InvariantCulture, $"<length {value.Length}>");
    }
}
