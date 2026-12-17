namespace Snip.Bat.Paging.Ranges;

/// <summary>
/// One <c>--line-range</c> or <c>--highlight-line</c> value, translated from bat 0.27.0's <c>LineRange</c>
/// (<c>src/line_range.rs</c>): <c>N</c>, <c>N:M</c>, <c>N:</c>, <c>:M</c>, <c>-N:</c>, <c>:-M</c>, <c>N:+K</c>,
/// <c>N:-K</c>, <c>N::C</c> and <c>N:M:C</c>.
/// </summary>
/// <param name="Lower">The first line of the range.</param>
/// <param name="Upper">The last line of the range.</param>
public readonly record struct LineRange(LineRangeBound Lower, LineRangeBound Upper)
{
    /// <summary>bat's message for an empty range.</summary>
    internal const string EmptyMessage = "Empty line range";

    /// <summary>bat's message for more than two colons.</summary>
    internal const string TooManyColonsMessage =
        "Line range contained too many ':' characters. Expected format: 'N', 'N:M', 'N::C', or 'N:M:C'";

    /// <summary>The range of every line, bat's default.</summary>
    public static LineRange All { get; } =
        new(LineRangeBound.Absolute(ulong.MinValue), LineRangeBound.Absolute(ulong.MaxValue));

    /// <summary>
    /// Parses one range value as bat 0.27.0 does.
    /// </summary>
    /// <param name="text">The value given to <c>-r</c> or <c>-H</c>.</param>
    /// <param name="range">The range, or <see cref="All"/> when the text does not parse.</param>
    /// <param name="error">
    /// bat's message (what follows <c>[bat error]: </c>, exit 1), or <see langword="null"/> when the text parses.
    /// </param>
    /// <returns><see langword="true"/> when the text parses.</returns>
    public static bool TryParse(string text, out LineRange range, out string? error)
    {
        ArgumentNullException.ThrowIfNull(text);
        range = All;
        if (text.Length == 0)
        {
            error = EmptyMessage;
            return false;
        }

        error = text[0] == ':' ? ParseOpenStart(text, ref range)
            : text[^1] == ':' ? ParseOpenEnd(text, ref range)
            : ParseColonSeparated(text, ref range);
        if (error is not null)
        {
            range = All;
        }

        return error is null;
    }

    /// <summary>
    /// Whether <paramref name="line"/> is inside this range, as bat's <c>is_inside</c>: a bound counted from the end
    /// is known only once <paramref name="maxBuffered"/> is final.
    /// </summary>
    /// <param name="line">The line number.</param>
    /// <param name="maxBuffered">The highest line number read ahead so far.</param>
    /// <returns><see langword="true"/> when the line is inside the range.</returns>
    public bool IsInside(ulong line, MaxBufferedLineNumber maxBuffered)
    {
        if (!maxBuffered.IsFinal && (Lower.CountsFromEnd || Upper.CountsFromEnd))
        {
            return !Lower.CountsFromEnd && Lower.Value <= line;
        }

        return Lower.Resolve(maxBuffered.Value) <= line && line <= Upper.Resolve(maxBuffered.Value);
    }

    private static string? ParseOpenStart(string text, ref LineRange range)
    {
        bool fromEnd = text.Length > 1 && text[1] == '-';
        string? error = RustUnsignedInteger.TryParse(text.AsSpan(fromEnd ? 2 : 1), out ulong value, out string? parseError)
            ? null
            : parseError;
        range = range with { Upper = new LineRangeBound(value, fromEnd) };
        return error;
    }

    private static string? ParseOpenEnd(string text, ref LineRange range)
    {
        bool fromEnd = text[0] == '-';
        ReadOnlySpan<char> number = fromEnd ? text.AsSpan(1, text.Length - 2) : text.AsSpan(0, text.Length - 1);
        string? error = RustUnsignedInteger.TryParse(number, out ulong value, out string? parseError) ? null : parseError;
        range = range with { Lower = new LineRangeBound(value, fromEnd) };
        return error;
    }

    private static string? ParseColonSeparated(string text, ref LineRange range)
    {
        string[] parts = text.Split(':');
        return parts.Length switch
        {
            1 => ParseSingle(parts[0], ref range),
            2 => ParsePair(parts[0], parts[1], ref range),
            3 when parts[1].Length == 0 => ParseAroundOneLine(parts[0], parts[2], ref range),
            3 => ParseBetweenLines(parts, ref range),
            _ => TooManyColonsMessage,
        };
    }

    private static string? ParseSingle(string number, ref LineRange range)
    {
        if (!RustUnsignedInteger.TryParse(number, out ulong line, out string? error))
        {
            return error;
        }

        range = new LineRange(LineRangeBound.Absolute(line), LineRangeBound.Absolute(line));
        return null;
    }

    private static string? ParsePair(string first, string second, ref LineRange range)
    {
        if (!RustUnsignedInteger.TryParse(first, out ulong lower, out string? error))
        {
            return error;
        }

        ulong upper;
        if (second.StartsWith('+'))
        {
            error = ParseExtraLines(second, out ulong more);
            upper = SaturatingAdd(lower, more);
        }
        else if (second.StartsWith('-'))
        {
            error = ParseExtraLines(second, out ulong prior);
            upper = lower;
            lower = SaturatingSubtract(lower, prior);
        }
        else
        {
            error = RustUnsignedInteger.TryParse(second, out upper, out string? upperError) ? null : upperError;
        }

        range = new LineRange(LineRangeBound.Absolute(lower), LineRangeBound.Absolute(upper));
        return error;
    }

    private static string? ParseExtraLines(string signed, out ulong count)
    {
        count = 0;
        bool parses = !(signed[0] == '-' && signed.Length > 1 && signed[1] == '+')
            && RustUnsignedInteger.TryParse(signed.AsSpan(1), out count, out _);
        return parses ? null : $"Invalid character after {signed[0]}";
    }

    private static string? ParseAroundOneLine(string line, string contextText, ref LineRange range) =>
        !RustUnsignedInteger.TryParse(line, out ulong start, out _) ? "Invalid line number in N::C format"
        : !RustUnsignedInteger.TryParse(contextText, out ulong context, out _) ? "Invalid context number in N::C format"
        : SetWithContext(start, start, context, ref range);

    private static string? ParseBetweenLines(string[] parts, ref LineRange range) =>
        !RustUnsignedInteger.TryParse(parts[0], out ulong start, out _) ? "Invalid start line number in N:M:C format"
        : !RustUnsignedInteger.TryParse(parts[1], out ulong end, out _) ? "Invalid end line number in N:M:C format"
        : !RustUnsignedInteger.TryParse(parts[2], out ulong context, out _) ? "Invalid context number in N:M:C format"
        : SetWithContext(start, end, context, ref range);

    private static string? SetWithContext(ulong start, ulong end, ulong context, ref LineRange range)
    {
        range = new LineRange(
            LineRangeBound.Absolute(SaturatingSubtract(start, context)),
            LineRangeBound.Absolute(SaturatingAdd(end, context)));
        return null;
    }

    private static ulong SaturatingAdd(ulong left, ulong right) =>
        ulong.MaxValue - left < right ? ulong.MaxValue : left + right;

    private static ulong SaturatingSubtract(ulong left, ulong right) => left > right ? left - right : 0;
}
