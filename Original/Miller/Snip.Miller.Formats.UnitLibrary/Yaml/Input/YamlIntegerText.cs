// Ported to C# from resolve.go of go.yaml.in/yaml/v3 v3.0.6 (Apache-2.0, Canonical Ltd), and changed. See Snip.Miller.Yaml.UnitLibrary/Licences.
namespace Snip.Miller.Formats.Yaml.Input;

/// <summary>Reads whole numbers as mlr's YAML library does: decimal, <c>0x</c>, <c>0o</c> and <c>0b</c>, and a leading zero as octal.</summary>
internal static class YamlIntegerText
{
    private const string Digits = "0123456789abcdef";
    private const ulong LargestNegative = 1UL << 63;

    /// <summary>Reads a whole number.</summary>
    /// <param name="text">The text without its <c>_</c> characters, starting with a digit or a sign.</param>
    /// <returns>The number, or <see langword="null"/> when the text is not one or does not fit in 64 bits.</returns>
    public static YamlScalarValue? Parse(string text) => ParseSigned(text, null) ?? ParseSignAfterPrefix(text);

    // The library cuts "0b" or "0o" off and reads the rest again, so a sign may follow: 0b-1 is -1.
    private static YamlScalarValue? ParseSignAfterPrefix(string text)
    {
        int numberBase = text.StartsWith("0b", StringComparison.Ordinal) ? 2 : text.StartsWith("0o", StringComparison.Ordinal) ? 8 : 0;
        return numberBase != 0 && text.Length > 2 && IsSign(text[2]) ? ParseSigned(text.AsSpan(2), numberBase) : null;
    }

    private static YamlScalarValue? ParseSigned(ReadOnlySpan<char> text, int? numberBase)
    {
        bool isSigned = IsSign(text[0]);
        ReadOnlySpan<char> digits = isSigned ? text[1..] : text;
        if (digits.IsEmpty || !TryReadMagnitude(digits, numberBase, out ulong magnitude))
        {
            return null;
        }

        return text[0] == '-' ? NegativeOf(magnitude) : PositiveOf(magnitude, isSigned);
    }

    private static YamlScalarValue? NegativeOf(ulong magnitude) =>
        magnitude <= LargestNegative ? YamlScalarValue.FromInteger((long)-(Int128)magnitude) : null;

    private static YamlScalarValue? PositiveOf(ulong magnitude, bool isSigned) =>
        magnitude <= long.MaxValue ? YamlScalarValue.FromInteger((long)magnitude)
        : isSigned ? null
        : YamlScalarValue.FromUnsignedInteger(magnitude);

    private static bool IsSign(char character) => character is '+' or '-';

    private static bool TryReadMagnitude(ReadOnlySpan<char> digits, int? givenBase, out ulong magnitude)
    {
        (int numberBase, int prefixLength) = givenBase is { } known ? (known, 0) : BaseOf(digits);
        magnitude = 0;
        foreach (char character in digits[prefixLength..])
        {
            int digit = Digits.IndexOf(char.ToLowerInvariant(character));
            if (digit < 0 || digit >= numberBase || magnitude > (ulong.MaxValue - (ulong)digit) / (ulong)numberBase)
            {
                return false;
            }

            magnitude = (magnitude * (ulong)numberBase) + (ulong)digit;
        }

        return true;
    }

    private static (int NumberBase, int PrefixLength) BaseOf(ReadOnlySpan<char> digits)
    {
        if (digits[0] != '0')
        {
            return (10, 0);
        }

        char letter = digits.Length >= 3 ? char.ToLowerInvariant(digits[1]) : '0';
        return letter switch
        {
            'b' => (2, 2),
            'o' => (8, 2),
            'x' => (16, 2),
            _ => (8, 1),
        };
    }
}
