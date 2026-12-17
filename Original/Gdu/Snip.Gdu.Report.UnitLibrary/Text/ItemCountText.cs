using System.Globalization;

namespace Snip.Gdu.Report.Text;

/// <summary>Formats an item count as gdu's <c>-C</c> column shows it (gdu's <c>SplitCount</c>).</summary>
public static class ItemCountText
{
    private static readonly (double Base, string Unit)[] Units = [(1e9, "G"), (1e6, "M"), (1e3, "k")];

    /// <summary>Formats an item count: the number below 1000, else one decimal and <c>k</c>, <c>M</c> or <c>G</c>.</summary>
    /// <param name="count">The item count.</param>
    /// <returns>The count as gdu shows it: <c>3</c>, <c>1.2k</c>.</returns>
    public static string Format(long count)
    {
        foreach ((double unitBase, string unit) in Units)
        {
            if (count >= unitBase)
            {
                return GoOneDecimalText.Format(count / unitBase) + unit;
            }
        }

        return count.ToString(CultureInfo.InvariantCulture);
    }
}
