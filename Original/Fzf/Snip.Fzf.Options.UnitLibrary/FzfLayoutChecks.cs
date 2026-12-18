using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fzf.Options;

/// <summary>fzf 0.76.0's checks of sizes: its <c>parseSize</c>, <c>parseMargin</c> and <c>parseTmuxOptions</c>.</summary>
internal static class FzfLayoutChecks
{
    private static readonly Regex SeparatorPattern = new("[,:]+", RegexOptions.CultureInvariant);

    private const string PopupExpected = " (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])";

    private static readonly string[] PopupPositions = ["center", "top", "up", "bottom", "down", "left", "right"];

    private static readonly FrozenDictionary<string, double> SpecialNumbers = new Dictionary<string, double>
    {
        ["inf"] = double.PositiveInfinity,
        ["+inf"] = double.PositiveInfinity,
        ["infinity"] = double.PositiveInfinity,
        ["+infinity"] = double.PositiveInfinity,
        ["-inf"] = double.NegativeInfinity,
        ["-infinity"] = double.NegativeInfinity,
        ["nan"] = double.NaN,
    }.ToFrozenDictionary(StringComparer.Ordinal);

    /// <summary>Parses an integer as Go's 64-bit <c>strconv.Atoi</c> does, or fails with <c>not a valid integer: VALUE</c>.</summary>
    public static long ParseGoInteger(string value) =>
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number)
            ? number
            : throw new FzfOptionsException($"not a valid integer: {value}");

    /// <summary>Checks a size, <c>N</c> or <c>N%</c> with a percentage of at most <paramref name="maximumPercent"/>, naming it <paramref name="label"/> in fzf's messages.</summary>
    public static void CheckSize(string value, int maximumPercent, string label)
    {
        double size = value.EndsWith('%') ? ParsePercent(value[..^1], maximumPercent, label) : ParseColumns(value, label);
        if (size < 0)
        {
            throw new FzfOptionsException($"{label} must be non-negative");
        }
    }

    /// <summary>Checks <c>--margin</c> or <c>--padding</c>: one to four comma-separated sizes.</summary>
    public static string CheckMargin(string value, string label)
    {
        string[] sizes = value.Split(',');
        if (sizes.Length > 4)
        {
            throw new FzfOptionsException($"invalid {label}: {value}");
        }

        foreach (string size in sizes)
        {
            CheckSize(size, 49, label);
        }

        return value;
    }

    /// <summary>Checks <c>--popup</c> and <c>--tmux</c>: <c>[POSITION][,SIZE[%]][,SIZE[%]][,border-native]</c>.</summary>
    public static string? CheckPopup(string? value)
    {
        if (value is null)
        {
            return value;
        }

        List<string> tokens = [.. SeparatorPattern.Split(value)];
        bool valid = tokens.Count <= 4 && PopupSizesAreValid(WithoutBorderNative(tokens));
        return valid ? value : throw new FzfOptionsException("invalid popup option: " + value + PopupExpected);
    }

    private static List<string> WithoutBorderNative(List<string> tokens)
    {
        tokens.Remove("border-native");
        if (tokens.Count > 0 && !PopupPositions.Contains(tokens[0]))
        {
            tokens.Insert(0, "center");
        }

        return tokens;
    }

    private static bool PopupSizesAreValid(List<string> tokens)
    {
        try
        {
            CheckPopupSize(tokens, 1, tokens.Count > 1);
            CheckPopupSize(tokens, 2, tokens.Count == 3);
            return true;
        }
        catch (FzfOptionsException)
        {
            return false;
        }
    }

    private static void CheckPopupSize(List<string> tokens, int index, bool present)
    {
        if (present)
        {
            CheckSize(tokens[index], 100, "size");
        }
    }

    private static double ParsePercent(string number, int maximumPercent, string label)
    {
        double percent = ParseGoFloat(number);
        return percent > maximumPercent ? throw new FzfOptionsException($"{label} too large (max: {maximumPercent}%)") : percent;
    }

    private static double ParseColumns(string value, string label) =>
        value.Contains('.', StringComparison.Ordinal)
            ? throw new FzfOptionsException($"{label} (without %) must be a non-negative integer")
            : ParseGoInteger(value);

    /// <summary>Parses a number as Go's <c>strconv.ParseFloat</c> does, with its <c>inf</c>, <c>infinity</c> and <c>nan</c> words, or fails with <c>not a valid number: VALUE</c>.</summary>
    private static double ParseGoFloat(string value)
    {
        const NumberStyles Style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent;
        if (SpecialNumbers.TryGetValue(value.ToLowerInvariant(), out double special))
        {
            return special;
        }

        return value.Any(char.IsAsciiDigit) && double.TryParse(value, Style, CultureInfo.InvariantCulture, out double number)
            ? number
            : throw new FzfOptionsException($"not a valid number: {value}");
    }
}
