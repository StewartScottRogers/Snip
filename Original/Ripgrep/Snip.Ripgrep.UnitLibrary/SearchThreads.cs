using System.Globalization;
using Snip.Ripgrep.Options.Flags;

namespace Snip.Ripgrep;

/// <summary>Decides how many threads a run uses.</summary>
internal static class SearchThreads
{
    private const int MostByDefault = 12;

    // More would only cost memory: each thread waits for the disk or a processor.
    private const int Most = 256;

    /// <summary>
    /// One for a sorted run or a single file; otherwise <c>-j</c>, then <c>RIPGREP_THREADS</c>, then the processor count
    /// up to 12. Zero counts as not given.
    /// </summary>
    /// <param name="settings">The parsed settings.</param>
    /// <param name="paths">Where the run searches.</param>
    /// <param name="environment">The machine.</param>
    /// <exception cref="RipgrepStoppedException"><c>RIPGREP_THREADS</c> is not a number.</exception>
    public static int Count(RipgrepSettings settings, SearchPaths paths, RipgrepEnvironment environment)
    {
        ulong chosen = settings.Threads is ulong given and > 0 ? given : ReadVariable(environment);
        if (settings.Sort is not null || paths.IsOneFile)
        {
            return 1;
        }

        return chosen > 0 ? (int)Math.Min(chosen, Most) : Math.Min(environment.ProcessorCount, MostByDefault);
    }

    private static ulong ReadVariable(RipgrepEnvironment environment)
    {
        if (environment.ReadVariable("RIPGREP_THREADS") is not string value)
        {
            return 0;
        }

        return ulong.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out ulong threads)
            ? threads
            : throw RipgrepStoppedException.FromRipgrep($"invalid RIPGREP_THREADS value: \"{value}\": {WhyNotANumber(value)}");
    }

    private static string WhyNotANumber(string value)
    {
        if (value.Length == 0)
        {
            return "cannot parse integer from empty string";
        }

        string digits = value.StartsWith('+') ? value[1..] : value;
        return digits.Length > 0 && digits.All(char.IsAsciiDigit) ? "number too large to fit in target type" : "invalid digit found in string";
    }
}
