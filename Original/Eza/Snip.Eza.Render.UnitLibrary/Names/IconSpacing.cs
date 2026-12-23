using Snip.Eza.Metadata;

namespace Snip.Eza.Render.Names;

/// <summary>Reads <c>EZA_ICON_SPACING</c>, the number of spaces eza prints between an icon and its name.</summary>
/// <remarks>
/// Measured on eza 0.23.5: unset means one space; the value is an unsigned 32-bit number with an optional leading <c>+</c>
/// (<c>0</c> prints no space, <c>007</c> seven); anything else exits 3 with a
/// message of Snip's own (ADR-0275) that ends with Rust's reason: <c>invalid digit found in string</c>
/// (or <c>cannot parse integer from empty string</c>, or <c>number too large to fit in target type</c> past 4294967295).
/// eza reads it only when <c>--icons</c> is <c>always</c> or <c>auto</c>, even on a pipe where <c>auto</c> shows no icon.
/// </remarks>
public static class IconSpacing
{
    /// <summary>The exit code eza gives an invalid value.</summary>
    public const int InvalidValueExitCode = 3;

    /// <summary>Reads the variable.</summary>
    /// <param name="variable">The variable's name, for the error: <c>EZA_ICON_SPACING</c> or <c>EXA_ICON_SPACING</c>.</param>
    /// <param name="value">Its value, or <see langword="null"/> when it is unset.</param>
    /// <returns>The spaces, or the error.</returns>
    public static IconSpacingResolution Resolve(string variable, string? value)
    {
        if (value is null)
        {
            return new IconSpacingResolution(1, null);
        }

        string? reason = ParseFailure(value, out uint spaces);
        return reason is null
            ? new IconSpacingResolution(spaces, null)
            : new IconSpacingResolution(0, $"eza: set {variable} to the number of spaces to print after an icon, or unset it; its value {RustDebugText.Quote(value)} was refused: {reason}");
    }

    private static string? ParseFailure(string value, out uint spaces)
    {
        spaces = 0;
        if (value.Length == 0)
        {
            return "cannot parse integer from empty string";
        }

        string digits = value.StartsWith('+') ? value[1..] : value;
        if (!IsDigits(digits))
        {
            return "invalid digit found in string";
        }

        return TryAccumulate(digits, out spaces) ? null : "number too large to fit in target type";
    }

    private static bool IsDigits(string digits) => digits.Length > 0 && digits.All(char.IsAsciiDigit);

    private static bool TryAccumulate(string digits, out uint spaces)
    {
        ulong total = 0;
        spaces = 0;
        foreach (char digit in digits)
        {
            total = (total * 10) + (ulong)(digit - '0');
            if (total > uint.MaxValue)
            {
                return false;
            }
        }

        spaces = (uint)total;
        return true;
    }
}
