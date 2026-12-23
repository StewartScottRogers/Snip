using System.Globalization;
using System.Text;

namespace Snip.Gdu.Options;

/// <summary>One line of a log as Go's <c>slog.TextHandler</c> writes it: <c>time=... level=INFO msg=analyzing path=/t</c>.</summary>
public static class GoLogLine
{
    /// <summary>Formats the line, its line feed included.</summary>
    /// <param name="time">The time, in the local time zone.</param>
    /// <param name="level">The level: <c>INFO</c>, <c>WARN</c> or <c>ERROR</c>.</param>
    /// <param name="message">The message.</param>
    /// <param name="attributes">The attributes after it.</param>
    public static string Format(DateTimeOffset time, string level, string message, params IReadOnlyList<(string Key, string Value)> attributes)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(attributes);
        StringBuilder line = new();
        line.Append("time=").Append(TimeText(time)).Append(" level=").Append(level).Append(" msg=").Append(Value(message));
        foreach ((string key, string value) in attributes)
        {
            line.Append(' ').Append(key).Append('=').Append(Value(value));
        }

        return line.Append('\n').ToString();
    }

    /// <summary>A Go <c>[]string</c> as an attribute's value: <c>[a b]</c>.</summary>
    /// <param name="items">The items.</param>
    public static string ListValue(IEnumerable<string> items) => $"[{string.Join(' ', items)}]";

    // Go's RFC 3339 with milliseconds writes Z for an offset of zero.
    private static string TimeText(DateTimeOffset time) =>
        time.ToString(time.Offset == TimeSpan.Zero ? "yyyy-MM-dd'T'HH:mm:ss.fff'Z'" : "yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);

    private static string Value(string text) => text.Length == 0 || text.EnumerateRunes().Any(NeedsQuotes) ? GoQuote.Quote(text) : text;

    // slog quotes for a space, '=', '"' and what does not print; a lone backslash or a DEL does not need it.
    private static bool NeedsQuotes(Rune rune) => rune.IsAscii
        ? rune.Value is <= ' ' or '=' or '"'
        : rune == Rune.ReplacementChar || !GoQuote.IsPrintable(rune);
}
