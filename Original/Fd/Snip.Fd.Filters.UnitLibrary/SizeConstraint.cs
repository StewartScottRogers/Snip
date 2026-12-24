using System.Globalization;
using System.Text.RegularExpressions;

namespace Snip.Fd.Filters;

/// <summary>
/// One of fd's <c>-S</c> constraints: an optional <c>+</c> (at least) or <c>-</c> (at most), a whole
/// number and a unit, compared without case: <c>b</c>; <c>k</c>, <c>m</c>, <c>g</c>, <c>t</c> (powers
/// of 1000) or <c>ki</c>, <c>mi</c>, <c>gi</c>, <c>ti</c> (powers of 1024), each with an optional
/// trailing <c>b</c>. Only a regular file, or a link to one, can meet one.
/// </summary>
/// <param name="Comparison">How the length is compared with <paramref name="Bytes"/>.</param>
/// <param name="Bytes">The limit in bytes.</param>
public sealed record SizeConstraint(SizeComparison Comparison, ulong Bytes)
{
    private static readonly Regex SizePattern = new(@"^([+-]?)([0-9]+)(b|[kmgt]i?b?)\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Dictionary<string, ulong> BytesByUnit = new(StringComparer.Ordinal)
    {
        [""] = 1UL,
        ["k"] = 1_000UL,
        ["m"] = 1_000_000UL,
        ["g"] = 1_000_000_000UL,
        ["t"] = 1_000_000_000_000UL,
        ["ki"] = 1UL << 10,
        ["mi"] = 1UL << 20,
        ["gi"] = 1UL << 30,
        ["ti"] = 1UL << 40,
    };

    /// <summary>Reads a <c>-S</c> value such as <c>+10k</c>.</summary>
    /// <param name="text">The value as given.</param>
    /// <param name="constraint">The constraint, or null when <paramref name="text"/> is not one.</param>
    /// <returns>Whether <paramref name="text"/> is a valid size constraint.</returns>
    public static bool TryParse(string text, out SizeConstraint? constraint)
    {
        constraint = null;
        Match match = SizePattern.Match(text);
        if (!match.Success || !ulong.TryParse(match.Groups[2].ValueSpan, NumberStyles.None, CultureInfo.InvariantCulture, out ulong count))
        {
            return false;
        }

        ulong unit = UnitBytes(match.Groups[3].Value.ToLowerInvariant().TrimEnd('b'));
        if (count > ulong.MaxValue / unit)
        {
            return false;
        }

        constraint = new SizeConstraint(ComparisonOf(match.Groups[1].Value), count * unit);
        return true;
    }

    /// <summary>Whether <paramref name="entry"/> has a length and it meets the constraint.</summary>
    /// <param name="entry">The entry.</param>
    public bool IsSatisfiedBy(FilterEntry entry)
    {
        ArgumentNullException.ThrowIfNull(entry);
        return entry.Length is long length && IsWithin((ulong)length);
    }

    private bool IsWithin(ulong length) => Comparison switch
    {
        SizeComparison.AtLeast => length >= Bytes,
        SizeComparison.AtMost => length <= Bytes,
        _ => length == Bytes,
    };

    private static SizeComparison ComparisonOf(string sign) => sign switch
    {
        "+" => SizeComparison.AtLeast,
        "-" => SizeComparison.AtMost,
        _ => SizeComparison.Exactly,
    };

    private static ulong UnitBytes(string unit) => BytesByUnit[unit];
}
