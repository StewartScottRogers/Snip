namespace Snip.Gdu;

/// <summary>One flag of a gdu command, as its help lists it.</summary>
/// <param name="Name">The long name, without dashes.</param>
/// <param name="Shorthand">The one letter shorthand, empty for none.</param>
/// <param name="ValueType">The value's type as the help names it (<c>string</c>, <c>int</c>, <c>strings</c>), empty for a boolean flag.</param>
/// <param name="Usage">The description, without the default pflag adds to it.</param>
internal sealed record GduCobraFlag(string Name, string Shorthand, string ValueType, string Usage)
{
    /// <summary>Whether the flag takes the next word as its value.</summary>
    public bool TakesValue => ValueType.Length > 0;

    /// <summary>Whether giving the flag again adds to its value (pflag's string slice).</summary>
    public bool IsRepeatable => ValueType == "strings";
}
