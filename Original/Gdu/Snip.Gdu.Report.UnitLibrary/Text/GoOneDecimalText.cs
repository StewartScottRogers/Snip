using System.Globalization;

namespace Snip.Gdu.Report.Text;

/// <summary>Formats a number with one decimal as Go's <c>fmt.Sprintf("%.1f")</c> does: from the exact binary value, a tie rounded to even.</summary>
internal static class GoOneDecimalText
{
    /// <summary>Formats a value with one decimal as Go's <c>%.1f</c> does.</summary>
    /// <param name="value">The value, finite.</param>
    /// <returns>The value with one decimal: 1.25 is <c>1.2</c>, 1.35 (just above in binary) is <c>1.4</c>.</returns>
    public static string Format(double value)
    {
        // A value halfway between two tenths is an odd number of quarters; .NET rounds those away from zero, Go to even.
        double quarters = value * 4;
        bool isTie = Math.Floor(quarters) == quarters && Math.Abs(quarters % 2) == 1;
        double rounded = isTie ? Math.Round(value * 10, MidpointRounding.ToEven) / 10 : value;
        return rounded.ToString("F1", CultureInfo.InvariantCulture);
    }
}
