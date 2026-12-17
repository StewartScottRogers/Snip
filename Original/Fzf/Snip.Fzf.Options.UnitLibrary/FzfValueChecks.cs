using System.Collections.Frozen;
using System.Globalization;

namespace Snip.Fzf.Options;

/// <summary>fzf's checks of single option values, each failing with fzf's measured message.</summary>
internal static class FzfValueChecks
{
    private static readonly string[] LabelPositionWords = ["center", "top", "bottom"];

    private static readonly FrozenDictionary<string, FzfScheme> Schemes =
        Enum.GetValues<FzfScheme>().ToFrozenDictionary(s => s.ToString().ToLowerInvariant(), StringComparer.Ordinal);

    private static readonly FrozenDictionary<string, FzfTiebreak> Criteria =
        Enum.GetValues<FzfTiebreak>().ToFrozenDictionary(t => t.ToString().ToLowerInvariant(), StringComparer.Ordinal);

    /// <summary>Parses an integer as Go's <c>strconv.Atoi</c> does, or gives <see langword="null"/>.</summary>
    public static int? TryParseInteger(string value) =>
        int.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int number) ? number : null;

    /// <summary>Parses an integer, or fails with <c>not a valid integer: VALUE</c>.</summary>
    public static int ParseInteger(string value) =>
        TryParseInteger(value) ?? throw new FzfOptionsException($"not a valid integer: {value}");

    /// <summary>Parses an integer of at least <paramref name="minimum"/>; fails with <paramref name="requiredMessage"/> when it is no integer and <paramref name="rangeMessage"/> when it is too small.</summary>
    public static int ParseBoundedInteger(string value, int minimum, string requiredMessage, string rangeMessage)
    {
        int number = TryParseInteger(value) ?? throw new FzfOptionsException(requiredMessage);
        return number >= minimum ? number : throw new FzfOptionsException(rangeMessage);
    }

    /// <summary>Checks an integer option value of at least <paramref name="minimum"/> and gives it back unchanged.</summary>
    public static string CheckBoundedInteger(string value, int minimum, string requiredMessage, string rangeMessage)
    {
        ParseBoundedInteger(value, minimum, requiredMessage, rangeMessage);
        return value;
    }

    /// <summary>Checks a field index expression and gives it back unchanged.</summary>
    public static string CheckRanges(string value)
    {
        FzfFieldExpressions.ParseRanges(value);
        return value;
    }

    /// <summary>Parses <c>--scheme</c>, ignoring case.</summary>
    public static FzfScheme ParseScheme(string value) =>
        Schemes.TryGetValue(value.ToLowerInvariant(), out FzfScheme scheme)
            ? scheme
            : throw new FzfOptionsException($"invalid scoring scheme: {value} (expected: default|path|history)");

    /// <summary>Parses <c>--tiebreak</c>'s comma-separated criteria, ignoring case.</summary>
    public static IReadOnlyList<FzfTiebreak> ParseTiebreak(string value)
    {
        List<FzfTiebreak> criteria = [];
        foreach (string name in value.Split(','))
        {
            FzfTiebreak criterion = ParseCriterion(name);
            if (criteria.Contains(criterion))
            {
                throw new FzfOptionsException($"duplicate sort criteria: {name}");
            }

            if (criteria.Contains(FzfTiebreak.Index))
            {
                throw new FzfOptionsException("index should be the last criterion");
            }

            criteria.Add(criterion);
        }

        return criteria;
    }

    /// <summary>Checks <c>--height=[~][-]HEIGHT[%]</c>.</summary>
    public static string CheckHeight(string value)
    {
        string height = value.StartsWith('~') ? value[1..] : value;
        bool percent = height.EndsWith('%');
        string number = percent ? height[..^1] : height;
        bool isDecimal = double.TryParse(number, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out _);
        if (TryParseInteger(number) is not null || (percent && isDecimal))
        {
            return value;
        }

        throw new FzfOptionsException(isDecimal ? "height (without %) must be a non-negative integer" : $"not a valid integer: {value}");
    }

    /// <summary>Checks <c>--min-height=HEIGHT[+]</c>.</summary>
    public static string CheckMinimumHeight(string value)
    {
        const string Message = "minimum height must be a non-negative integer";
        ParseBoundedInteger(value.EndsWith('+') ? value[..^1] : value, 0, Message, Message);
        return value;
    }

    /// <summary>Checks a label position: an integer or <c>center</c>, optionally with <c>:top</c> or <c>:bottom</c>.</summary>
    public static string CheckLabelPosition(string value)
    {
        foreach (string part in value.Split(':'))
        {
            if (!LabelPositionWords.Contains(part))
            {
                ParseInteger(part);
            }
        }

        return value;
    }

    /// <summary>Checks that a <c>--bind</c> expression names an action.</summary>
    public static string CheckBinding(string value) =>
        value.Contains(':', StringComparison.Ordinal) ? value : throw new FzfOptionsException($"bind action not specified: {value}");

    /// <summary>Checks <c>--layout</c>.</summary>
    public static string CheckLayout(string value) =>
        value is "default" or "reverse" or "reverse-list" ? value : throw new FzfOptionsException("invalid layout (expected: default / reverse / reverse-list)");

    /// <summary>Checks <c>--wrap</c>'s optional mode.</summary>
    public static string? CheckWrapMode(string? value) =>
        value is null or "char" or "word" ? value : throw new FzfOptionsException($"invalid wrap mode: {value} (expected: char or word)");

    /// <summary>Splits <c>--expect</c>'s comma-separated key names.</summary>
    public static IReadOnlyList<string> ParseKeyNames(string value) =>
        value.Length > 0 ? value.Split(',') : throw new FzfOptionsException("key names required");

    private static FzfTiebreak ParseCriterion(string name) =>
        Criteria.TryGetValue(name.ToLowerInvariant(), out FzfTiebreak criterion) ? criterion : throw new FzfOptionsException($"invalid sort criterion: {name}");
}
