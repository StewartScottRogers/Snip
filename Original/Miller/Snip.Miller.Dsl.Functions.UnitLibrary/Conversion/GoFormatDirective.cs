namespace Snip.Miller.Dsl.Functions.ConversionFunctions;

/// <summary>
/// The flags, width and precision of one Go <c>fmt</c> directive (<c>%-08.3f</c>), parsed as Go's
/// <c>doPrintf</c> does: <c>-</c> turns zero padding off, and a <c>.</c> is a precision only when
/// something follows it.
/// </summary>
internal sealed class GoFormatDirective
{
    private const string FlagCharacters = "#0+- ";
    private const int LargestNumberReadOn = 1_000_000;

    private string flags = string.Empty;

    /// <summary>Gets a value indicating whether <c>+</c> was given: always print a sign.</summary>
    public bool Plus => this.flags.Contains('+', StringComparison.Ordinal);

    /// <summary>Gets a value indicating whether <c>-</c> was given: pad on the right.</summary>
    public bool Minus => this.flags.Contains('-', StringComparison.Ordinal);

    /// <summary>Gets a value indicating whether a space flag was given: a space where a plus sign would go.</summary>
    public bool Space => this.flags.Contains(' ', StringComparison.Ordinal);

    /// <summary>Gets a value indicating whether <c>0</c> was given and not cancelled by <c>-</c>: pad with zeros.</summary>
    public bool Zero => this.flags.Contains('0', StringComparison.Ordinal) && !this.Minus;

    /// <summary>Gets a value indicating whether <c>#</c> was given: the alternate form.</summary>
    public bool Sharp => this.flags.Contains('#', StringComparison.Ordinal);

    /// <summary>Gets the width, or <see langword="null"/> when none was given.</summary>
    public int? Width { get; private set; }

    /// <summary>Gets the precision, or <see langword="null"/> when none was given.</summary>
    public int? Precision { get; private set; }

    /// <summary>Parses the directive that starts just after a <c>%</c>.</summary>
    /// <param name="format">The format string.</param>
    /// <param name="start">The index just after the <c>%</c>.</param>
    /// <param name="verbIndex">The index of the verb, or the format's length when there is none.</param>
    /// <returns>The directive.</returns>
    public static GoFormatDirective Parse(string format, int start, out int verbIndex)
    {
        int index = start;
        while (index < format.Length && FlagCharacters.Contains(format[index], StringComparison.Ordinal))
        {
            index++;
        }

        GoFormatDirective directive = new() { flags = format[start..index] };
        directive.Width = ReadNumber(format, ref index);
        if (index + 1 < format.Length && format[index] == '.')
        {
            index++;
            directive.Precision = ReadNumber(format, ref index) ?? 0;
        }

        verbIndex = index;
        return directive;
    }

    /// <summary>Pads <paramref name="text"/> to the width, with zeros when <see cref="Zero"/> is set, on the right when <see cref="Minus"/> is.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The padded text.</returns>
    public string Pad(string text) => this.Pad(text, this.Zero ? '0' : ' ');

    /// <summary>Pads <paramref name="text"/> to the width with spaces, on the right when <see cref="Minus"/> is set.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The padded text.</returns>
    public string PadWithSpaces(string text) => this.Pad(text, ' ');

    /// <summary>Reads a width or a precision as Go's <c>parsenum</c> does: one that passes a million with digits still to come swallows the rest of the format, so the directive has no verb.</summary>
    private static int? ReadNumber(string format, ref int index)
    {
        int start = index;
        int number = 0;
        while (index < format.Length && char.IsAsciiDigit(format[index]))
        {
            if (number > LargestNumberReadOn)
            {
                index = format.Length;
                return null;
            }

            number = (number * 10) + (format[index] - '0');
            index++;
        }

        return index == start ? null : number;
    }

    private string Pad(string text, char padding)
    {
        int length = text.EnumerateRunes().Count();
        if (this.Width is not int width || length >= width)
        {
            return text;
        }

        string fill = new(padding, width - length);
        return this.Minus ? text + fill : fill + text;
    }
}
