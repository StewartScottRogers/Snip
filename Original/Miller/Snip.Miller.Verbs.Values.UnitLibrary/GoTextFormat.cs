using System.Text;

namespace Snip.Miller.Verbs.Values;

/// <summary>
/// A format with one <c>%</c>, applied to one string as Go's <c>fmt.Sprintf</c> applies it, including what Go writes for a
/// directive that does not fit: <c>%!d(string=x)</c>, <c>%!(NOVERB)</c>, <c>%!(BADWIDTH)</c>. An argument index
/// (<c>%[1]s</c>) is not read.
/// </summary>
internal sealed class GoTextFormat
{
    private const string FlagCharacters = "#0+- ";
    private const int LargestNumberReadOn = 1_000_000;

    private static readonly Dictionary<string, Func<GoTextFormat, string, string>> Formatters = new(StringComparer.Ordinal)
    {
        [string.Empty] = (_, value) => $"%!(NOVERB)%!(EXTRA string={value})",
        ["s"] = (format, value) => format.Pad(format.Truncate(value)),
        ["v"] = (format, value) => format.PadAsValue(value),
        ["w"] = (format, value) => $"%!w(string={format.PadAsValue(value)})",
        ["q"] = (format, value) => format.Pad(format.Quote(format.Truncate(value))),
        ["T"] = (format, _) => format.Pad(format.Truncate("string")),
    };

    private readonly string text;
    private int index;
    private string flags = string.Empty;
    private int width;
    private int precision = int.MaxValue;
    private string complaints = string.Empty;

    private GoTextFormat(string text)
    {
        this.text = text;
        this.index = text.IndexOf('%', StringComparison.Ordinal);
        this.Before = text[..this.index];
    }

    private string Before { get; }

    private string Verb { get; set; } = string.Empty;

    private string After { get; set; } = string.Empty;

    /// <summary>Gets a value indicating whether a <c>*</c> took the string as the width or precision, so that none is left for the verb.</summary>
    private bool StringIsTaken => this.complaints.Length > 0;

    /// <summary>Reads a format.</summary>
    /// <param name="format">A format with exactly one <c>%</c>.</param>
    /// <returns>The format.</returns>
    public static GoTextFormat Parse(string format)
    {
        GoTextFormat parsed = new(format);
        parsed.ReadFlags();
        parsed.width = parsed.ReadNumberOrStar("%!(BADWIDTH)") ?? 0;
        if (parsed.index + 1 < format.Length && format[parsed.index] == '.')
        {
            parsed.index++;
            parsed.precision = parsed.ReadNumberOrStar("%!(BADPREC)") ?? 0;
        }

        parsed.ReadVerb();
        return parsed;
    }

    /// <summary>Formats a string.</summary>
    /// <param name="value">The string.</param>
    /// <returns>The text Go gives.</returns>
    public string Format(string value)
    {
        string body = this.StringIsTaken ? this.WithoutString() : this.WithString(value);
        return this.Before + this.complaints + body + this.After;
    }

    private void ReadFlags()
    {
        int start = ++this.index;
        while (this.index < this.text.Length && FlagCharacters.Contains(this.text[this.index], StringComparison.Ordinal))
        {
            this.index++;
        }

        this.flags = this.text[start..this.index];
    }

    /// <summary>Reads a width or a precision. A <c>*</c> asks for an int, which a string is not.</summary>
    private int? ReadNumberOrStar(string complaint)
    {
        if (this.index < this.text.Length && this.text[this.index] == '*')
        {
            this.index++;
            this.complaints += complaint;
            return null;
        }

        return this.ReadNumber();
    }

    /// <summary>Reads digits. A number that passes a million with digits still to come swallows the rest of the format, as Go's <c>parsenum</c> has it.</summary>
    private int? ReadNumber()
    {
        int start = this.index;
        int number = 0;
        while (this.index < this.text.Length && char.IsAsciiDigit(this.text[this.index]))
        {
            if (number > LargestNumberReadOn)
            {
                this.index = this.text.Length;
                return null;
            }

            number = (number * 10) + (this.text[this.index++] - '0');
        }

        return this.index == start ? null : number;
    }

    private void ReadVerb()
    {
        if (this.index < this.text.Length)
        {
            Rune.DecodeFromUtf16(this.text.AsSpan(this.index), out Rune verb, out int length);
            this.Verb = verb.ToString();
            this.After = this.text[(this.index + length)..];
        }
    }

    private string WithoutString() => this.Verb.Length == 0 ? "%!(NOVERB)" : $"%!{this.Verb}(MISSING)";

    private string WithString(string value) =>
        Formatters.TryGetValue(this.Verb, out Func<GoTextFormat, string, string>? formatter)
            ? formatter(this, value)
            : $"%!{this.Verb}(string={this.Pad(this.Truncate(value))})";

    private string PadAsValue(string value)
    {
        string truncated = this.Truncate(value);
        return this.Pad(this.HasFlag('#') ? GoQuotedText.Quote(truncated, asciiOnly: false) : truncated);
    }

    private string Quote(string value) =>
        this.HasFlag('#') && GoQuotedText.CanBackquote(value) ? $"`{value}`" : GoQuotedText.Quote(value, asciiOnly: this.HasFlag('+'));

    private bool HasFlag(char flag) => this.flags.Contains(flag, StringComparison.Ordinal);

    private string Truncate(string value)
    {
        int length = 0;
        int kept = 0;
        foreach (Rune rune in value.EnumerateRunes())
        {
            if (kept++ == this.precision)
            {
                return value[..length];
            }

            length += rune.Utf16SequenceLength;
        }

        return value;
    }

    private string Pad(string value)
    {
        int missing = this.width - value.EnumerateRunes().Count();
        if (missing <= 0)
        {
            return value;
        }

        return this.HasFlag('-') ? value + new string(' ', missing) : new string(this.HasFlag('0') ? '0' : ' ', missing) + value;
    }
}
