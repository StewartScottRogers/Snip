using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>The rg options that <c>snip search</c> parses but refuses, because the part they need is not ported (ADR-0176).</summary>
internal static class RipgrepUnportedOptions
{
    private static readonly (Func<RipgrepSettings, bool> IsSet, string Name)[] WhenSearching =
    [
        (settings => settings.RegexSizeLimit is not null, "--regex-size-limit"),
    ];

    /// <summary>Refuses the first option that is not ported.</summary>
    /// <param name="settings">The parsed settings.</param>
    /// <exception cref="RipgrepStoppedException">There is one.</exception>
    public static void Refuse(RipgrepSettings settings)
    {
        if (settings.RunMode == RipgrepRunMode.Search && WhenSearching.FirstOrDefault(option => option.IsSet(settings)).Name is string name)
        {
            throw RipgrepStoppedException.NotYetPorted(name);
        }
    }
}
