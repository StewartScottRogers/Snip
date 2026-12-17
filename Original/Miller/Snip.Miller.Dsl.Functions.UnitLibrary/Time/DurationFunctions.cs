using System.Globalization;

namespace Snip.Miller.Dsl.Functions.TimeFunctions;

/// <summary>
/// Miller's duration conversions: <c>sec2dhms</c>, <c>fsec2dhms</c>, <c>sec2hms</c>, <c>fsec2hms</c> and
/// their inverses <c>dhms2sec</c>, <c>dhms2fsec</c>, <c>hms2sec</c> and <c>hms2fsec</c>.
/// </summary>
internal static class DurationFunctions
{
    private const long MicrosecondsPerSecond = 1_000_000;

    private const string DhmsUnits = "smhd";

    private static readonly double[] DhmsUnitSeconds = [1, 60, 3600, 86_400];

    /// <summary><c>sec2dhms(int)</c>: <c>5d18h53m20s</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text, or an error for a non-int.</returns>
    public static MillerValue SecondsToDhms(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        if (seconds.Kind != MillerValueKind.Int)
        {
            return MillerValue.Error;
        }

        (string sign, long magnitude) = Split(seconds.IntValue);
        return MillerValue.FromString(sign + FormatDhms(magnitude, null));
    }

    /// <summary><c>fsec2dhms(number)</c>: <c>5d18h53m20.250000s</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text, or an error for a non-number.</returns>
    public static MillerValue FloatSecondsToDhms(MillerFunctionCall call)
    {
        if (!TryGetMicroseconds(call.Arguments[0], out string sign, out long microseconds))
        {
            return MillerValue.Error;
        }

        long whole = microseconds / MicrosecondsPerSecond;
        return MillerValue.FromString(sign + FormatDhms(whole, Fraction(microseconds)));
    }

    /// <summary><c>sec2hms(int)</c>: <c>01:23:20</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text, or an error for a non-int.</returns>
    public static MillerValue SecondsToHms(MillerFunctionCall call)
    {
        MillerValue seconds = call.Arguments[0];
        if (seconds.Kind != MillerValueKind.Int)
        {
            return MillerValue.Error;
        }

        (string sign, long magnitude) = Split(seconds.IntValue);
        return MillerValue.FromString(sign + FormatHms(magnitude));
    }

    /// <summary><c>fsec2hms(number)</c>: <c>01:23:20.250000</c>.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The text, or an error for a non-number.</returns>
    public static MillerValue FloatSecondsToHms(MillerFunctionCall call) =>
        TryGetMicroseconds(call.Arguments[0], out string sign, out long microseconds)
            ? MillerValue.FromString(sign + FormatHms(microseconds / MicrosecondsPerSecond) + "." + Fraction(microseconds))
            : MillerValue.Error;

    /// <summary><c>dhms2sec(text)</c>: <c>5d18h53m20s</c> to 500000.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int seconds, or an error.</returns>
    public static MillerValue DhmsToSeconds(MillerFunctionCall call)
    {
        double? seconds = ParseDhms(call.Arguments[0], integerParts: true);
        return seconds is double value ? MillerValue.FromInt((long)value) : MillerValue.Error;
    }

    /// <summary><c>dhms2fsec(text)</c>: <c>5d18h53m20.25s</c> to 500000.25.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue DhmsToFloatSeconds(MillerFunctionCall call)
    {
        double? seconds = ParseDhms(call.Arguments[0], integerParts: false);
        return seconds is double value ? MillerValue.FromFloat(value) : MillerValue.Error;
    }

    /// <summary><c>hms2sec(text)</c>: <c>01:23:20</c> to 5000.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The int seconds, or an error.</returns>
    public static MillerValue HmsToSeconds(MillerFunctionCall call)
    {
        double? seconds = ParseHms(call.Arguments[0], integerSeconds: true);
        return seconds is double value ? MillerValue.FromInt((long)value) : MillerValue.Error;
    }

    /// <summary><c>hms2fsec(text)</c>: <c>01:23:20.25</c> to 5000.25.</summary>
    /// <param name="call">The call.</param>
    /// <returns>The float seconds, or an error.</returns>
    public static MillerValue HmsToFloatSeconds(MillerFunctionCall call)
    {
        double? seconds = ParseHms(call.Arguments[0], integerSeconds: false);
        return seconds is double value ? MillerValue.FromFloat(value) : MillerValue.Error;
    }

    private static (string Sign, long Magnitude) Split(long seconds) => seconds < 0 ? ("-", -seconds) : (string.Empty, seconds);

    private static bool TryGetMicroseconds(MillerValue seconds, out string sign, out long microseconds)
    {
        sign = string.Empty;
        microseconds = 0;
        if (!seconds.IsNumeric)
        {
            return false;
        }

        double value = seconds.Kind == MillerValueKind.Int ? seconds.IntValue : seconds.FloatValue;
        sign = value < 0 ? "-" : string.Empty;
        microseconds = (long)Math.Round(Math.Abs(value) * MicrosecondsPerSecond, MidpointRounding.ToEven);
        return true;
    }

    private static string Fraction(long microseconds) => (microseconds % MicrosecondsPerSecond).ToString("D6", CultureInfo.InvariantCulture);

    private static string FormatDhms(long seconds, string? fraction)
    {
        long days = seconds / 86_400;
        long hours = seconds / 3600 % 24;
        long minutes = seconds / 60 % 60;
        string tail = fraction is null ? "s" : "." + fraction + "s";
        string padded = (seconds % 60).ToString("D2", CultureInfo.InvariantCulture) + tail;
        if (days > 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{days}d{hours:D2}h{minutes:D2}m{padded}");
        }

        if (hours > 0)
        {
            return string.Create(CultureInfo.InvariantCulture, $"{hours}h{minutes:D2}m{padded}");
        }

        return minutes > 0
            ? string.Create(CultureInfo.InvariantCulture, $"{minutes}m{padded}")
            : (seconds % 60).ToString(CultureInfo.InvariantCulture) + tail;
    }

    private static string FormatHms(long seconds) =>
        string.Create(CultureInfo.InvariantCulture, $"{seconds / 3600:D2}:{seconds / 60 % 60:D2}:{seconds % 60:D2}");

    private static double? ParseDhms(MillerValue text, bool integerParts)
    {
        if (text.Kind != MillerValueKind.String)
        {
            return null;
        }

        string input = text.OutputText;
        bool negative = input.StartsWith('-');
        double? total = SumDhmsParts(input[(negative ? 1 : 0)..], integerParts);
        return negative ? -total : total;
    }

    private static double? SumDhmsParts(string remaining, bool integerParts)
    {
        double total = 0;
        while (remaining.Length > 0)
        {
            double? part = ReadDhmsPart(ref remaining, integerParts);
            if (part is not double value)
            {
                return null;
            }

            total += value;
        }

        return total;
    }

    private static double? ReadDhmsPart(ref string remaining, bool integerParts)
    {
        int position = 0;
        double? number = GoScanner.ReadNumber(remaining, ref position, integerParts);
        string unit = GoScanner.ReadWord(remaining, ref position);
        if (number is not double value || unit.Length == 0)
        {
            return null;
        }

        remaining = unit[1..];
        int unitIndex = DhmsUnits.IndexOf(unit[0], StringComparison.Ordinal);
        return unitIndex < 0 ? null : value * DhmsUnitSeconds[unitIndex];
    }

    private static double? ParseHms(MillerValue text, bool integerSeconds)
    {
        if (text.Kind != MillerValueKind.String)
        {
            return null;
        }

        string input = text.OutputText;
        bool negative = input.StartsWith('-');
        double? total = SumHmsFields(input, negative ? 1 : 0, integerSeconds);
        return negative ? -total : total;
    }

    private static double? SumHmsFields(string input, int position, bool integerSeconds)
    {
        double total = 0;
        for (int field = 0; field < 3; field++)
        {
            if (field > 0 && !GoScanner.ReadLiteral(input, ref position, ':'))
            {
                return null;
            }

            double? value = GoScanner.ReadNumber(input, ref position, (field < 2) | integerSeconds);
            if (value is not double number)
            {
                return null;
            }

            total = (total * 60) + number;
        }

        return total;
    }
}
