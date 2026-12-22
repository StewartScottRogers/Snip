using System.Globalization;
using Snip.Fzf.Options;

namespace Snip.Fzf.Finder.Settings;

/// <summary>Spells <c>--nth</c> as fzf 0.76.0 does in <c>FZF_NTH</c> (<c>newRange</c> and <c>RangesToString</c>, <c>src/tokenizer.go</c>, MIT): <c>1..</c> is <c>..</c>.</summary>
internal static class FzfNthText
{
    /// <summary>The text of field ranges.</summary>
    /// <param name="ranges">The ranges.</param>
    /// <returns>The text, empty for no range.</returns>
    public static string Of(IReadOnlyList<FzfFieldRange> ranges) => string.Join(',', ranges.Select(Of));

    // As RangesToString does, a range from the last field loses its end: -1..3 is -1.
    private static string Of(FzfFieldRange range)
    {
        (int? begin, int? end) = OpenEnded(range);
        if (begin == end)
        {
            return begin is null ? ".." : NumberOf(begin);
        }

        return begin == -1 ? NumberOf(begin) : $"{NumberOf(begin)}..{NumberOf(end)}";
    }

    // fzf's newRange: a range from the first field or to the last is open there.
    private static (int? Begin, int? End) OpenEnded(FzfFieldRange range) =>
        (range.Begin == 1 && range.End != 1 ? null : range.Begin, range.End == -1 ? null : range.End);

    private static string NumberOf(int? field) => field?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
}
