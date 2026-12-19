namespace Snip.Fzf.Filter;

/// <summary>
/// Follows whether a background colour is set through one escape sequence, as fzf 0.76.0's <c>interpretCode</c> in
/// <c>src/ansi.go</c> does for the background alone.
/// </summary>
internal sealed class FzfSgrBackground
{
    // fzf's state256: 0 reads plain codes, 1 follows 38/48/58, 2 reads a 256-colour index, 10 to 12 read red, green and blue.
    private const int PlainCodes = 0;
    private const int ColourKind = 1;
    private const int PaletteIndex = 2;
    private const int Red = 10;
    private const int Blue = 12;

    private bool background;
    private int extendedStep;
    private bool extendingBackground;

    private FzfSgrBackground(bool background) => this.background = background;

    /// <summary>Returns whether a background colour is set after <paramref name="escapeSequence"/>.</summary>
    /// <param name="escapeSequence">One escape sequence, as <see cref="FzfAnsiCodes"/> finds them.</param>
    /// <param name="backgroundBefore">Whether a background colour was set before it.</param>
    /// <returns>Whether a background colour is set after it; only an SGR sequence (<c>ESC [ ... m</c>) changes it.</returns>
    public static bool After(string escapeSequence, bool backgroundBefore)
    {
        if (!escapeSequence.StartsWith("\u001b[", StringComparison.Ordinal) || !escapeSequence.EndsWith('m'))
        {
            return backgroundBefore;
        }

        // ESC [ m resets, as does a sequence with no number in it.
        return escapeSequence.Length > 3 && new FzfSgrBackground(backgroundBefore).Apply(escapeSequence[2..^1]);
    }

    private bool Apply(string parameters)
    {
        int numbers = 0;
        string rest = parameters;
        while (rest.Length > 0)
        {
            (long number, char separator, rest) = NextParameter(rest);
            if (number != -1)
            {
                numbers++;
                rest = this.Interpret(number, separator, rest);
            }
        }

        // An unfinished 48;5 or 48;2 clears the background.
        return numbers > 0 && this.background && !(this.extendedStep > PlainCodes && this.extendingBackground);
    }

    private string Interpret(long number, char separator, string rest)
    {
        switch (this.extendedStep)
        {
            case PlainCodes:
                return this.InterpretPlain(number, separator, rest);
            case ColourKind:
                this.extendedStep = number switch { 2 => Red, 5 => PaletteIndex, _ => PlainCodes };
                return rest;
            case PaletteIndex:
            case Red:
                this.background |= this.extendingBackground;
                this.extendedStep = this.extendedStep == Red ? Red + 1 : PlainCodes;
                return rest;
            default:
                this.extendedStep = this.extendedStep == Blue ? PlainCodes : this.extendedStep + 1;
                return rest;
        }
    }

    private string InterpretPlain(long number, char separator, string rest)
    {
        if (StartsExtendedColour(number))
        {
            this.extendingBackground = number == 48;
            this.extendedStep = ColourKind;
            return rest;
        }

        this.background = BackgroundAfterPlainCode(number, this.background);

        // SGR 4:N reads its underline style from the next parameter.
        return IsUnderlineStyle(number, separator) ? NextParameter(rest).Remaining : rest;
    }

    // 38, 48 and 58 start a 256-colour or RGB foreground, background or underline colour.
    private static bool StartsExtendedColour(long number) => number is 38 or 48 or 58;

    private static bool IsUnderlineStyle(long number, char separator) => number == 4 && separator == ':';

    // 0 and 49 clear the background, 40 to 47 and 100 to 107 set it, and every other code leaves it.
    private static bool BackgroundAfterPlainCode(long number, bool background) =>
        number is not (0 or 49) && (IsBackgroundColour(number) || background);

    private static bool IsBackgroundColour(long number) => number is (>= 40 and <= 47) or (>= 100 and <= 107);

    // fzf's parseAnsiCode: the number before the first ; or :, or -1 when it is empty or not all digits.
    private static (long Number, char Separator, string Remaining) NextParameter(string parameters)
    {
        int end = parameters.IndexOfAny([';', ':']);
        return end < 0
            ? (ToNumber(parameters), '\0', string.Empty)
            : (ToNumber(parameters[..end]), parameters[end], parameters[(end + 1)..]);
    }

    // Wraps around on overflow as Go's int arithmetic does, so an over-long number is never an error.
    private static long ToNumber(string digits)
    {
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
        {
            return -1;
        }

        long number = 0;
        foreach (char digit in digits)
        {
            number = unchecked((number * 10) + (digit - '0'));
        }

        return number;
    }
}
