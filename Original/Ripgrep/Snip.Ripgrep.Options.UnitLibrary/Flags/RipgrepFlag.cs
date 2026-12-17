namespace Snip.Ripgrep.Options.Flags;

/// <summary>One ripgrep flag: its names, whether it takes a value, and what it does to the settings.</summary>
/// <param name="LongName">The long name without <c>--</c>, or <see langword="null"/> for a flag with only a short name.</param>
/// <param name="ShortName">The one-letter short name, or <see langword="null"/>.</param>
/// <param name="TakesValue">Whether the flag takes a value.</param>
/// <param name="Apply">Returns the settings with the flag applied; the value is empty for a switch.</param>
internal sealed record RipgrepFlag(string? LongName, char? ShortName, bool TakesValue, Func<RipgrepSettings, string, RipgrepSettings> Apply)
{
    /// <summary>A flag that takes no value.</summary>
    public static RipgrepFlag Switch(string? longName, char? shortName, Func<RipgrepSettings, RipgrepSettings> apply) =>
        new(longName, shortName, false, (settings, _) => apply(settings));

    /// <summary>A flag that takes a value.</summary>
    public static RipgrepFlag Valued(string longName, char? shortName, Func<RipgrepSettings, string, RipgrepSettings> apply) =>
        new(longName, shortName, true, apply);
}
