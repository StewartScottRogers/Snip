using System.Collections.Frozen;
using System.Globalization;
using System.Text.RegularExpressions;
using Snip.Fzf.Options.Typed.Sizes;

namespace Snip.Fzf.Options;

/// <summary>
/// fzf 0.76.0's parsers of sizes: its <c>parseSize</c>, <c>parseHeight</c>, <c>parseMargin</c>, <c>parseLayout</c>,
/// <c>parseTmuxOptions</c> and the <c>--min-height</c> rule, giving the typed values <see cref="FzfSizes"/> holds.
/// </summary>
internal static class FzfLayoutChecks
{
    private static readonly Regex SeparatorPattern = new("[,:]+", RegexOptions.CultureInvariant);

    private const string PopupExpected = " (expected: [center|top|bottom|left|right][,SIZE[%]][,SIZE[%]][,border-native])";

    private static readonly FrozenDictionary<string, FzfPopup> PopupPlacements = new Dictionary<string, FzfPopup>
    {
        ["center"] = FzfPopup.Default,
        ["top"] = FzfPopup.Default with { Position = FzfPopupPosition.Up, Width = FzfSize.Percent(100) },
        ["up"] = FzfPopup.Default with { Position = FzfPopupPosition.Up, Width = FzfSize.Percent(100) },
        ["bottom"] = FzfPopup.Default with { Position = FzfPopupPosition.Down, Width = FzfSize.Percent(100) },
        ["down"] = FzfPopup.Default with { Position = FzfPopupPosition.Down, Width = FzfSize.Percent(100) },
        ["left"] = FzfPopup.Default with { Position = FzfPopupPosition.Left, Height = FzfSize.Percent(100) },
        ["right"] = FzfPopup.Default with { Position = FzfPopupPosition.Right, Height = FzfSize.Percent(100) },
    }.ToFrozenDictionary(StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, FzfLayout> Layouts = new Dictionary<string, FzfLayout>
    {
        ["default"] = FzfLayout.Default,
        ["reverse"] = FzfLayout.Reverse,
        ["reverse-list"] = FzfLayout.ReverseList,
    }.ToFrozenDictionary(StringComparer.Ordinal);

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

    /// <summary>Checks <paramref name="value"/> with <paramref name="parse"/>, fzf's parser of the option, and gives it back unchanged.</summary>
    public static string Check<T>(string value, Func<string, T> parse)
    {
        parse(value);
        return value;
    }

    /// <summary>Parses an integer as Go's 64-bit <c>strconv.Atoi</c> does, or fails with <c>not a valid integer: VALUE</c>.</summary>
    public static long ParseGoInteger(string value) =>
        long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number)
            ? number
            : throw new FzfOptionsException($"not a valid integer: {value}");

    /// <summary>Parses a size, <c>N</c> or <c>N%</c> with a percentage of at most <paramref name="maximumPercent"/>, naming it <paramref name="label"/> in fzf's messages.</summary>
    public static FzfSize ParseSize(string value, int maximumPercent, string label)
    {
        FzfSize size = value.EndsWith('%')
            ? FzfSize.Percent(ParsePercent(value[..^1], maximumPercent, label))
            : FzfSize.Fixed(ParseColumns(value, label));
        return size.Value < 0 ? throw new FzfOptionsException($"{label} must be non-negative") : size;
    }

    /// <summary>Parses <c>--height=[~][-]HEIGHT[%]</c>, a percentage of at most 100.</summary>
    public static FzfHeight ParseHeight(string value)
    {
        bool adaptive = value.StartsWith('~');
        string afterTilde = adaptive ? value[1..] : value;
        bool fromTerminalHeight = afterTilde.StartsWith('-');
        string size = fromTerminalHeight ? afterTilde[1..] : afterTilde;
        return new FzfHeight(ParseSize(size, 100, "height"), adaptive, fromTerminalHeight);
    }

    /// <summary>Parses <c>--min-height=HEIGHT[+]</c>.</summary>
    public static FzfMinimumHeight ParseMinimumHeight(string value)
    {
        const string Message = "minimum height must be a non-negative integer";
        bool addsSectionLines = value.EndsWith('+');
        int lines = FzfValueChecks.ParseBoundedInteger(addsSectionLines ? value[..^1] : value, 0, Message, Message);
        return new FzfMinimumHeight(lines, addsSectionLines);
    }

    /// <summary>Parses <c>--layout</c>.</summary>
    public static FzfLayout ParseLayout(string value) =>
        Layouts.TryGetValue(value, out FzfLayout layout)
            ? layout
            : throw new FzfOptionsException("invalid layout (expected: default / reverse / reverse-list)");

    /// <summary>Checks <c>--margin</c> or <c>--padding</c> and gives it back unchanged.</summary>
    public static string CheckMargin(string value, string label)
    {
        ParseMargin(value, label);
        return value;
    }

    /// <summary>
    /// Parses <c>--margin</c> or <c>--padding</c>: one to four comma-separated sizes of at most 49%, spread as
    /// <c>TRBL</c>, <c>TB,RL</c>, <c>T,RL,B</c> or <c>T,R,B,L</c>.
    /// </summary>
    public static FzfSides ParseMargin(string value, string label)
    {
        string[] parts = value.Split(',');
        if (parts.Length > 4)
        {
            throw new FzfOptionsException($"invalid {label}: {value}");
        }

        FzfSize[] sizes = [.. parts.Select(part => ParseSize(part, 49, label))];
        return sizes.Length switch
        {
            1 => new FzfSides(sizes[0], sizes[0], sizes[0], sizes[0]),
            2 => new FzfSides(sizes[0], sizes[1], sizes[0], sizes[1]),
            3 => new FzfSides(sizes[0], sizes[1], sizes[2], sizes[1]),
            _ => new FzfSides(sizes[0], sizes[1], sizes[2], sizes[3]),
        };
    }

    /// <summary>Checks <c>--popup</c> and <c>--tmux</c> and gives the value back unchanged.</summary>
    public static string? CheckPopup(string? value)
    {
        ParsePopup(value);
        return value;
    }

    /// <summary>
    /// Parses <c>--popup</c> and <c>--tmux</c>: <c>[POSITION][,SIZE[%]][,SIZE[%]][,border-native]</c>, or the
    /// default popup when no value is given.
    /// </summary>
    public static FzfPopup ParsePopup(string? value)
    {
        if (value is null)
        {
            return FzfPopup.Default;
        }

        List<string> tokens = [.. SeparatorPattern.Split(value)];
        FzfOptionsException invalid = new("invalid popup option: " + value + PopupExpected);
        if (tokens.Count > 4)
        {
            throw invalid;
        }

        bool borderNative = tokens.Remove("border-native");
        if (!PopupPlacements.TryGetValue(tokens.Count > 0 ? tokens[0] : "center", out FzfPopup? placement))
        {
            tokens.Insert(0, "center");
            placement = FzfPopup.Default;
        }

        try
        {
            return WithPopupSizes(placement, tokens) with { BorderNative = borderNative };
        }
        catch (FzfOptionsException)
        {
            throw invalid;
        }
    }

    /// <summary>Applies the sizes after the position: two sizes are the width and height, one size the side the position leaves free.</summary>
    private static FzfPopup WithPopupSizes(FzfPopup placement, List<string> tokens)
    {
        FzfSize first = tokens.Count > 1 ? ParseSize(tokens[1], 100, "size") : default;
        return tokens.Count switch
        {
            3 => placement with { Width = first, Height = ParseSize(tokens[2], 100, "size") },
            2 => WithOneSize(placement, first),
            _ => placement,
        };
    }

    private static FzfPopup WithOneSize(FzfPopup placement, FzfSize size) => placement.Position switch
    {
        FzfPopupPosition.Up or FzfPopupPosition.Down => placement with { Height = size },
        FzfPopupPosition.Left or FzfPopupPosition.Right => placement with { Width = size },
        _ => placement with { Width = size, Height = size },
    };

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
