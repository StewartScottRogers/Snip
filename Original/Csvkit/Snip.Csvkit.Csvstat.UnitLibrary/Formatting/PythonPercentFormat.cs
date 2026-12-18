using System.Globalization;
using System.Numerics;
using System.Text;
using Snip.Csvkit.Agate.Aggregations;
using Snip.Csvkit.Agate.Csv;
using Snip.Csvkit.Agate.Types.Values;

namespace Snip.Csvkit.Csvstat.Formatting;

/// <summary>
/// CPython 3.14's <c>str % args</c> (<c>PyUnicode_Format</c> in <c>Objects/unicodeobject.c</c>) for the arguments
/// <c>locale.format_string</c> gives it in csvstat: a finite <see cref="PythonDecimal"/> or a <see cref="string"/>.
/// Each <c>%</c> reads an optional <c>(key)</c>, flags <c>-+ #0</c>, a width, a precision, one of <c>h l L</c> and
/// a conversion, and is laid out by <c>unicode_format_arg_output</c>.
/// </summary>
internal static class PythonPercentFormat
{
    /// <summary>The largest number of digits Python 3.14 converts an <c>int</c> to (<c>sys.get_int_max_str_digits()</c>).</summary>
    private const int IntMaxStrDigits = 4300;

    private const string IntegerConversions = "diuoxX";

    private const string IndexConversions = "oxX";

    private const string FloatConversions = "eEfFgG";

    private const string TruncatedConversions = "sra";

    private const string LengthModifiers = "hlL";

    private const string Flags = "-+ #0";

    /// <summary>Ports <c>PyUnicode_Format(format, args)</c>.</summary>
    /// <param name="format">The format.</param>
    /// <param name="arguments">The arguments, each a <see cref="PythonDecimal"/> or a <see cref="string"/>.</param>
    /// <returns>The formatted text.</returns>
    /// <exception cref="PythonException">The <c>TypeError</c> or <c>ValueError</c> CPython raises.</exception>
    public static string Format(string format, IReadOnlyList<object> arguments)
    {
        StringBuilder output = new();
        FormatState state = new(format, arguments);
        int position = 0;
        while (position < format.Length)
        {
            int percent = format.IndexOf('%', position);
            if (percent < 0)
            {
                output.Append(format, position, format.Length - position);
                break;
            }

            output.Append(format, position, percent - position);
            position = FormatArgument(state, percent + 1, output);
        }

        return state.ArgumentIndex < arguments.Count
            ? throw TypeError("not all arguments converted during string formatting")
            : output.ToString();
    }

    /// <summary>Ports <c>unicode_format_arg</c>: <c>%%</c> is a <c>%</c>; anything else is parsed, formatted and laid out.</summary>
    private static int FormatArgument(FormatState state, int position, StringBuilder output)
    {
        if (position < state.Format.Length && state.Format[position] == '%')
        {
            output.Append('%');
            return position + 1;
        }

        Specification specification = Parse(state, position);
        object argument = state.NextArgument();
        (string text, bool numeric) = Convert(specification, argument, state.Position - 1);
        output.Append(Layout(text, numeric, specification));
        return state.Position;
    }

    /// <summary>Ports <c>unicode_format_arg_parse</c>.</summary>
    private static Specification Parse(FormatState state, int position)
    {
        state.Start(position);
        if (state.Current == '(')
        {
            throw TypeError("format requires a mapping");
        }

        Specification specification = new();
        while (state.Next() && specification.TakeFlag(state.Current))
        {
        }

        specification.Width = ParseNumber(state, "width too big", long.MaxValue);
        ParsePrecision(state, specification);
        SkipLengthModifier(state);
        specification.Conversion = state.Remaining < 0 ? throw new PythonException("ValueError", "incomplete format") : state.Current;
        return specification;
    }

    /// <summary>A <c>.</c> and the precision after it; a missing number is 0.</summary>
    private static void ParsePrecision(FormatState state, Specification specification)
    {
        if (state.Current == '.')
        {
            state.Next();
            specification.Precision = Math.Max(ParseNumber(state, "precision too big", int.MaxValue), 0);
        }
    }

    /// <summary>One of the length modifiers <c>h l L</c>, which are read and ignored.</summary>
    private static void SkipLengthModifier(FormatState state)
    {
        if (state.Remaining >= 0 && LengthModifiers.Contains(state.Current, StringComparison.Ordinal))
        {
            state.Next();
        }
    }

    /// <summary>
    /// The width or precision: <c>*</c> takes an argument, which is never an <c>int</c> here (<c>* wants int</c>); digits
    /// are read while they fit; anything else leaves it unset (-1).
    /// </summary>
    private static long ParseNumber(FormatState state, string tooBig, long limit)
    {
        if (state.Current == '*')
        {
            state.NextArgument();
            throw TypeError("* wants int");
        }

        if (!char.IsAsciiDigit(state.Current))
        {
            return -1;
        }

        long number = state.Current - '0';
        while (state.Next() && char.IsAsciiDigit(state.Current))
        {
            int digit = state.Current - '0';
            number = number > (limit - digit) / 10 ? throw new PythonException("ValueError", tooBig) : (number * 10) + digit;
        }

        return number;
    }

    /// <summary>Ports <c>unicode_format_arg_format</c>: the text for one conversion, and whether it is a number (<c>arg-&gt;sign</c>).</summary>
    private static (string Text, bool Numeric) Convert(Specification specification, object argument, int index)
    {
        if (IntegerConversions.Contains(specification.Conversion, StringComparison.Ordinal))
        {
            return (FormatInteger(specification, argument), true);
        }

        if (FloatConversions.Contains(specification.Conversion, StringComparison.Ordinal))
        {
            return (FormatFloat(specification, argument), true);
        }

        return (ConvertText(specification.Conversion, argument, index), false);
    }

    /// <summary>The conversions that are not numbers: <c>s r a c</c>.</summary>
    private static string ConvertText(char conversion, object argument, int index) => conversion switch
    {
        's' => argument.ToString()!,
        'r' => Repr(argument),
        'a' => Ascii(Repr(argument)),
        'c' => FormatCharacter(argument),
        _ => throw UnsupportedCharacter(conversion, index),
    };

    /// <summary>
    /// <c>mainformatlong</c> and <c>_PyUnicode_FormatLong</c> for <c>d i u</c>: <c>int(Decimal)</c> (toward zero), its
    /// digits zero-filled to the precision; <c>o x X</c> need <c>__index__</c>, which neither type has.
    /// </summary>
    private static string FormatInteger(Specification specification, object argument)
    {
        char conversion = specification.Conversion;
        bool needsIndex = IndexConversions.Contains(conversion, StringComparison.Ordinal);
        if (argument is not PythonDecimal number || needsIndex)
        {
            string required = needsIndex ? "an integer" : "a real number";
            throw TypeError($"%{conversion} format: {required} is required, not {TypeName(argument)}");
        }

        string digits = IntegerDigits(number);
        string sign = number.IsNegative && digits != "0" ? "-" : string.Empty;
        return sign + digits.PadLeft((int)Math.Max(specification.Precision, digits.Length), '0');
    }

    /// <summary>The digits of <c>int(number)</c>, refusing more than <see cref="IntMaxStrDigits"/> as <c>str(int)</c> does.</summary>
    private static string IntegerDigits(PythonDecimal number)
    {
        BigInteger wholeDigits = number.Coefficient.Length + number.Exponent;
        if (wholeDigits > IntMaxStrDigits)
        {
            throw new PythonException("ValueError", $"Exceeds the limit ({IntMaxStrDigits} digits) for integer string conversion; use sys.set_int_max_str_digits() to increase the limit");
        }

        if (number.Exponent >= 0)
        {
            string whole = number.Coefficient + new string('0', (int)number.Exponent);
            return whole.TrimStart('0') is { Length: > 0 } trimmed ? trimmed : "0";
        }

        return wholeDigits > 0 ? number.Coefficient[..(int)wholeDigits] : "0";
    }

    /// <summary><c>formatfloat</c>: <c>float(argument)</c> (a string raises <c>TypeError</c>), then <see cref="PythonFloatFormat"/>.</summary>
    private static string FormatFloat(Specification specification, object argument)
    {
        if (argument is not PythonDecimal number)
        {
            throw TypeError($"must be real number, not {TypeName(argument)}");
        }

        int precision = specification.Precision < 0 ? 6 : (int)specification.Precision;
        return PythonFloatFormat.Format(PythonDecimalArithmetic.ToFloat(number), specification.Conversion, precision, specification.Alternate);
    }

    /// <summary><c>formatchar</c>: a one-character string; a <c>Decimal</c> has no <c>__index__</c>.</summary>
    private static string FormatCharacter(object argument)
    {
        if (argument is string { Length: 1 } character)
        {
            return character;
        }

        string what = argument is string text ? $"a string of length {text.Length}" : TypeName(argument);
        throw TypeError($"%c requires an int or a unicode character, not {what}");
    }

    /// <summary>
    /// Ports <c>unicode_format_arg_output</c>: <c>s r a</c> cut to the precision; a number's sign (or <c>+</c>, or a
    /// space) written before zero fill or after space fill; then the width filled on the left, or on the right with <c>-</c>.
    /// </summary>
    private static string Layout(string text, bool numeric, Specification specification)
    {
        if (IsFastPath(text, specification))
        {
            return text;
        }

        bool truncated = TruncatedConversions.Contains(specification.Conversion, StringComparison.Ordinal) && specification.Precision >= 0;
        int length = truncated ? (int)Math.Min(text.Length, specification.Precision) : text.Length;
        (string sign, int start) = Sign(text, numeric, specification);
        string body = text.Substring(start, length - start);
        return Pad(sign, body, numeric && specification.Zero, specification);
    }

    /// <summary>
    /// The width filled with spaces after the text for <c>-</c>; otherwise with zeroes between sign and digits, or with
    /// spaces before the sign.
    /// </summary>
    private static string Pad(string sign, string body, bool zeroFill, Specification specification)
    {
        int padding = (int)Math.Max(0, specification.Width - body.Length - sign.Length);
        if (specification.LeftJustify)
        {
            return sign + body + new string(' ', padding);
        }

        return zeroFill ? sign + new string('0', padding) + body : new string(' ', padding) + sign + body;
    }

    /// <summary>The fast path: nothing to pad, cut or sign.</summary>
    private static bool IsFastPath(string text, Specification specification) =>
        specification.Width <= text.Length
        && (specification.Precision == -1 || specification.Precision >= text.Length)
        && !specification.Plus
        && !specification.Blank;

    /// <summary>A number's sign: its own <c>-</c> or <c>+</c>, else <c>+</c> for the flag, else a space for the flag.</summary>
    private static (string Sign, int Start) Sign(string text, bool numeric, Specification specification)
    {
        if (!numeric)
        {
            return (string.Empty, 0);
        }

        if (text[0] is '-' or '+')
        {
            return (text[..1], 1);
        }

        return (FlagSign(specification), 0);
    }

    /// <summary><c>+</c> for the <c>+</c> flag, else a space for the space flag, else nothing.</summary>
    private static string FlagSign(Specification specification)
    {
        if (specification.Plus)
        {
            return "+";
        }

        return specification.Blank ? " " : string.Empty;
    }

    /// <summary><c>repr()</c>: <c>Decimal('...')</c>, or a string in quotes as Python quotes it.</summary>
    private static string Repr(object argument) =>
        argument is PythonDecimal number ? $"Decimal('{number}')" : PythonStringRepr.Repr((string)argument);

    /// <summary><c>ascii()</c>: the <c>repr</c> with every character past ASCII escaped.</summary>
    private static string Ascii(string repr)
    {
        StringBuilder output = new();
        foreach (Rune rune in repr.EnumerateRunes())
        {
            output.Append(rune.Value switch
            {
                < 0x80 => rune.ToString(),
                < 0x100 => string.Create(CultureInfo.InvariantCulture, $"\\x{rune.Value:x2}"),
                < 0x10000 => string.Create(CultureInfo.InvariantCulture, $"\\u{rune.Value:x4}"),
                _ => string.Create(CultureInfo.InvariantCulture, $"\\U{rune.Value:x8}"),
            });
        }

        return output.ToString();
    }

    private static string TypeName(object argument) => argument is PythonDecimal ? "decimal.Decimal" : "str";

    private static PythonException UnsupportedCharacter(char conversion, int index)
    {
        char shown = conversion is >= (char)31 and <= (char)126 ? conversion : '?';
        return new PythonException("ValueError", string.Create(CultureInfo.InvariantCulture, $"unsupported format character '{shown}' (0x{(int)conversion:x}) at index {index}"));
    }

    private static PythonException TypeError(string message) => new("TypeError", message);

    /// <summary>The flags, width, precision and conversion of one <c>%</c> (<c>unicode_format_arg_t</c>).</summary>
    private sealed class Specification
    {
        private readonly bool[] flags = new bool[Flags.Length];

        public bool LeftJustify => flags[0];

        public bool Plus => flags[1];

        public bool Blank => flags[2];

        public bool Alternate => flags[3];

        public bool Zero => flags[4];

        public long Width { get; set; } = -1;

        public long Precision { get; set; } = -1;

        public char Conversion { get; set; }

        /// <summary>Sets the flag <paramref name="character"/> stands for; <see langword="false"/> when it is not a flag.</summary>
        public bool TakeFlag(char character)
        {
            int flag = Flags.IndexOf(character, StringComparison.Ordinal);
            if (flag < 0)
            {
                return false;
            }

            flags[flag] = true;
            return true;
        }
    }

    /// <summary>
    /// The formatter's position in the format (<c>fmtpos</c>, <c>fmtcnt</c>, <c>arg-&gt;ch</c>) and in the arguments
    /// (<c>argidx</c>), read one character at a time as the C code reads it.
    /// </summary>
    private sealed class FormatState(string format, IReadOnlyList<object> arguments)
    {
        public string Format { get; } = format;

        public int Position { get; private set; }

        public int Remaining { get; private set; }

        public char Current { get; private set; }

        public int ArgumentIndex { get; private set; }

        /// <summary>Peeks at the character after a <c>%</c> (<c>\0</c> past the end) with nothing yet consumed.</summary>
        public void Start(int position)
        {
            Position = position;
            Remaining = Format.Length - position;
            Current = position < Format.Length ? Format[position] : '\0';
        }

        /// <summary><c>if (--fmtcnt &gt;= 0) { ch = READ(fmtpos); fmtpos++; }</c>.</summary>
        public bool Next()
        {
            if (--Remaining < 0)
            {
                return false;
            }

            Current = Format[Position++];
            return true;
        }

        /// <summary>Ports <c>unicode_format_getnextarg</c>.</summary>
        public object NextArgument() =>
            ArgumentIndex < arguments.Count ? arguments[ArgumentIndex++] : throw TypeError("not enough arguments for format string");
    }
}
