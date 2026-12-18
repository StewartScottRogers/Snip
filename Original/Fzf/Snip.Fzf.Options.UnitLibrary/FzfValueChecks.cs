using System.Collections.Frozen;
using System.Globalization;

namespace Snip.Fzf.Options;

/// <summary>fzf's checks of single option values, each failing with fzf's measured message.</summary>
internal static class FzfValueChecks
{
    private static readonly string[] LabelPositionWords = ["center", "top", "bottom"];

    private static readonly string[] InfoStyles = ["default", "right", "inline", "inline-right", "hidden"];

    private static readonly string[] WalkerOptions = ["file", "dir", "hidden", "follow", ""];

    private static readonly string[] BorderStyles =
    [
        "line", "inline", "rounded", "sharp", "bold", "block", "thinblock", "double", "dashed", "horizontal", "vertical",
        "top", "bottom", "left", "right", "none",
    ];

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

    /// <summary>Checks <c>--layout</c>.</summary>
    public static string CheckLayout(string value) =>
        value is "default" or "reverse" or "reverse-list" ? value : throw new FzfOptionsException("invalid layout (expected: default / reverse / reverse-list)");

    /// <summary>Checks <c>--wrap</c>'s optional mode.</summary>
    public static string? CheckWrapMode(string? value) =>
        value is null or "char" or "word" ? value : throw new FzfOptionsException($"invalid wrap mode: {value} (expected: char or word)");

    /// <summary>Checks and splits <c>--expect</c>'s comma-separated key names.</summary>
    public static IReadOnlyList<string> ParseKeyNames(string value) => FzfKeyNames.ParseKeyChords(value, "key names required");

    /// <summary>Checks a border style given to <c>--border</c> and the other border options; a left-out style is fzf's default.</summary>
    public static string? CheckOptionalBorder(string? value) => value is null ? value : CheckBorder(value);

    /// <summary>Checks <c>--list-border</c>'s style, which may be anything but <c>line</c>.</summary>
    public static string? CheckListBorder(string? value) =>
        CheckOptionalBorder(value) == "line" ? throw new FzfOptionsException("list border cannot be 'line'") : value;

    /// <summary>Checks <c>--style</c>: <c>default</c>, <c>minimal</c> or <c>full[:BORDER_STYLE]</c>.</summary>
    public static string CheckStyle(string value)
    {
        if (value.ToLowerInvariant() is "default" or "minimal")
        {
            return value;
        }

        string[] parts = value.Split(':', 2);
        return parts[0] == "full" ? CheckFullStyleBorder(value, parts) : throw new FzfOptionsException($"unsupported style preset: {value}");
    }

    /// <summary>Checks <c>--info</c>: <c>default</c>, <c>right</c>, <c>hidden</c> or <c>inline[-right][:PREFIX]</c>.</summary>
    public static string CheckInfoStyle(string value) =>
        InfoStyles.Contains(value) || value.StartsWith("inline:", StringComparison.Ordinal) || value.StartsWith("inline-right:", StringComparison.Ordinal)
            ? value
            : throw new FzfOptionsException("invalid info style (expected: default|right|hidden|inline[-right][:PREFIX])");

    /// <summary>Checks <c>--walker</c>'s comma-separated options, ignoring case; <c>file</c> or <c>dir</c> must be among them.</summary>
    public static string CheckWalker(string value)
    {
        string[] options = value.ToLowerInvariant().Split(',');
        string? invalid = options.FirstOrDefault(option => !WalkerOptions.Contains(option));
        if (invalid is not null)
        {
            throw new FzfOptionsException($"invalid walker option: {invalid}");
        }

        return options.Contains("file") || options.Contains("dir")
            ? value
            : throw new FzfOptionsException("at least one of 'file' or 'dir' should be specified");
    }

    /// <summary>Checks <c>--listen</c>'s optional address: a <c>.sock</c> path, or <c>[HOST:]PORT</c> with a port up to 65535.</summary>
    public static string? CheckListenAddress(string? value)
    {
        if (value is null || value.EndsWith(".sock", StringComparison.Ordinal))
        {
            return value;
        }

        string[] parts = value.Split(':', 3);
        return parts.Length <= 2 ? CheckListenPort(value, parts[^1]) : throw new FzfOptionsException($"invalid listen address: {value}");
    }

    private static string CheckListenPort(string value, string port) =>
        TryParseInteger(port) is >= 0 and <= 65535 ? value : throw new FzfOptionsException($"invalid listen port: {port}");

    private static string CheckFullStyleBorder(string value, string[] parts)
    {
        if (parts.Length == 2 && parts[1].Length > 0)
        {
            CheckBorder(parts[1]);
        }

        return value;
    }

    /// <summary>Checks <c>--marker-multi-line</c>: its first line is empty or takes three or six columns.</summary>
    public static string CheckMultiLineMarker(string value)
    {
        string marker = FirstLine(value);
        int width = FzfDisplayWidth.Of(marker);
        return marker.Length == 0 || width is 3 or 6 ? value : throw new FzfOptionsException($"invalid total marker width: {width} (expected: 0, 3 or 6)");
    }

    /// <summary>The text up to its first line feed, as fzf keeps of a sign.</summary>
    public static string FirstLine(string value) => value.Split('\n', 2)[0];

    private static string CheckBorder(string value) =>
        BorderStyles.Contains(value)
            ? value
            : throw new FzfOptionsException("invalid border style (expected: rounded|sharp|bold|block|thinblock|double|dashed|horizontal|vertical|top|bottom|left|right|line|inline|none)");

    private static FzfTiebreak ParseCriterion(string name) =>
        Criteria.TryGetValue(name.ToLowerInvariant(), out FzfTiebreak criterion) ? criterion : throw new FzfOptionsException($"invalid sort criterion: {name}");
}
