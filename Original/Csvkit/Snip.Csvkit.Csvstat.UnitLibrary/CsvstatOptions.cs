using System.Numerics;

namespace Snip.Csvkit.Csvstat;

/// <summary>What the statistics read from <c>self.args</c> and <c>kwargs</c> in <c>_calculate_stat</c> (<c>csvkit/utilities/csvstat.py</c> lines 227-245).</summary>
/// <param name="DecimalFormat">The <c>--decimal-format</c>.</param>
/// <param name="NoGroupingSeparator">Whether <c>-G</c> was given.</param>
/// <param name="JsonOutput">Whether <c>--json</c> was given, which leaves decimals unformatted.</param>
/// <param name="FrequencyCount">The most frequent values <c>get_freq</c> keeps.</param>
public sealed record CsvstatOptions(string DecimalFormat, bool NoGroupingSeparator, bool JsonOutput, BigInteger FrequencyCount);
