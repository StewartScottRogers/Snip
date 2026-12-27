using System.Buffers;
using System.Globalization;
using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// What every record writer passes each field name and value through just before it writes it, after the format's own
/// escaping and after measuring its width, as mlr 6.24.0 does in <c>pkg/colorizer</c>. NIDX output, which mlr leaves alone,
/// takes its control characters as text too, without colours; YAML output has its own escapes.
/// </summary>
public sealed record FieldTextStyle
{
    private const char Delete = '\u007F';

    /// <summary>
    /// The characters a terminal may obey: the C0 controls but tab, line feed and carriage return, DEL, the C1 controls (U+0080 to U+009F), and
    /// the bytes 80 to 9F that are not part of UTF-8, as <see cref="MillerTextEncoding"/> holds them. The second half of a surrogate pair can be
    /// one of the latter too.
    /// </summary>
    private static readonly SearchValues<char> TerminalControls =
        SearchValues.Create([.. Enumerable.Range(0, ' ').Select(code => (char)code).Where(control => control is not ('\t' or '\n' or '\r')), Delete, .. Enumerable.Range('\u0080', 0x20).Select(code => (char)code), .. Enumerable.Range('\udc80', 0x20).Select(code => (char)code)]);

    /// <summary>Gets the style that changes nothing.</summary>
    public static FieldTextStyle Unchanged { get; } = new();

    /// <summary>
    /// Gets the style of what the run writes anywhere but at the end of its chain (files, commands, redirects and JSON text inside a
    /// value): control characters stay, also at a terminal, and the colours are the run's <see cref="MillerRunColours"/>.
    /// </summary>
    public static FieldTextStyle AwayFromTheTerminal => MillerRunColours.Current is { } colours ? new() { Colours = colours } : Unchanged;

    /// <summary>Gets whether control characters are written as text (<c>^[</c> for ESC), so that data cannot drive the terminal it is shown on.</summary>
    public bool ControlCharactersAsText { get; init; }

    /// <summary>
    /// Gets the colours put around each name and value, or <see langword="null"/> for none. They go around the text once its own control
    /// characters are dealt with, so data can neither add to them nor end up inside them.
    /// </summary>
    public MillerTextColours? Colours { get; init; }

    /// <summary>Gives a field name as it is written.</summary>
    /// <param name="text">The name, with the format's own quotes and escapes.</param>
    /// <returns>The text to write.</returns>
    public string Name(string text)
    {
        string shown = this.WithoutControls(text);
        return this.Colours is null ? shown : this.Colours.Name(shown);
    }

    /// <summary>Gives a field value as it is written.</summary>
    /// <param name="text">The value, with the format's own quotes and escapes.</param>
    /// <returns>The text to write.</returns>
    public string Value(string text)
    {
        string shown = this.WithoutControls(text);
        return this.Colours is null ? shown : this.Colours.Value(shown);
    }

    /// <summary>
    /// Gives a name or value with its control characters as text when the style asks for it: <c>^</c> and the character 0x40
    /// higher, and <c>^?</c> for DEL, as in mlr. A C1 control is <c>\u009b</c> and a byte 80 to 9F that is not part of UTF-8 is <c>\x9b</c>, where
    /// mlr writes both as they are (ADR-0415). Tab, line feed, carriage return and everything from U+00A0 stay. CSV asks for this before it decides
    /// on quotes; doing it twice changes nothing more.
    /// </summary>
    /// <param name="text">The name or value.</param>
    /// <returns>The text.</returns>
    public string WithoutControls(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!this.ControlCharactersAsText || !text.AsSpan().ContainsAny(TerminalControls))
        {
            return text;
        }

        StringBuilder shown = new(text.Length + 8);
        for (int index = 0; index < text.Length; index++)
        {
            if (!TerminalControls.Contains(text[index]) || IsSecondHalf(text, index))
            {
                shown.Append(text[index]);
            }
            else
            {
                AppendControl(shown, text[index]);
            }
        }

        return shown.ToString();
    }

    /// <summary>Tells whether a unit is the second half of a pair, which can look like a byte that is not UTF-8.</summary>
    private static bool IsSecondHalf(string text, int index) => index > 0 && char.IsSurrogatePair(text[index - 1], text[index]);

    private static void AppendControl(StringBuilder shown, char control)
    {
        if (control <= Delete)
        {
            shown.Append('^').Append((char)(control ^ 0x40));
        }
        else if (char.IsSurrogate(control))
        {
            shown.Append(CultureInfo.InvariantCulture, $"\\x{(byte)control:x2}");
        }
        else
        {
            shown.Append(CultureInfo.InvariantCulture, $"\\u{(int)control:x4}");
        }
    }
}
