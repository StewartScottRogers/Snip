namespace Snip.Jq.Builtins.Dates;

/// <summary>The C locale's names of days and months, which every platform's <c>strftime</c> and <c>strptime</c> use.</summary>
internal static class JqEnglishNames
{
    /// <summary>The length of an abbreviated name.</summary>
    public const int AbbreviationLength = 3;

    /// <summary>Gets the days of the week, from Sunday.</summary>
    public static string[] Days { get; } = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

    /// <summary>Gets the months, from January.</summary>
    public static string[] Months { get; } =
    [
        "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December",
    ];
}
