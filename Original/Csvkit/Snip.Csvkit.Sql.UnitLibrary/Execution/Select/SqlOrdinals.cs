using System.Globalization;

namespace Snip.Csvkit.Sql.Execution.Select;

/// <summary>English ordinals as SQLite's messages write them: <c>1st</c>, <c>2nd</c>, <c>3rd</c>, <c>11th</c>, <c>21st</c>.</summary>
internal static class SqlOrdinals
{
    /// <summary>The ordinal of a positive number.</summary>
    internal static string Of(int number)
    {
        string suffix = (number % 100) is >= 11 and <= 13 ? "th" : (number % 10) switch
        {
            1 => "st",
            2 => "nd",
            3 => "rd",
            _ => "th",
        };
        return number.ToString(CultureInfo.InvariantCulture) + suffix;
    }
}
