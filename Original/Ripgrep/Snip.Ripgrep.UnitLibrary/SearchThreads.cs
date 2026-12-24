using System.Globalization;
using Snip.Ripgrep.Logging;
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
    /// <param name="isOneFile">Whether the run searches one file only.</param>
    /// <param name="environment">The machine.</param>
    /// <param name="log">Where <c>--debug</c> tells the number and <c>--trace</c> what gave it; null without them.</param>
    /// <exception cref="RipgrepStoppedException"><c>RIPGREP_THREADS</c> is not a number.</exception>
    public static int Count(RipgrepSettings settings, bool isOneFile, RipgrepEnvironment environment, RipgrepLog? log)
    {
        ThreadChoice choice = Choose(settings, isOneFile, environment);
        if (log is not null)
        {
            Log(log, choice);
        }

        return (int)Math.Min(choice.Number, Most);
    }

    private static ThreadChoice Choose(RipgrepSettings settings, bool isOneFile, RipgrepEnvironment environment)
    {
        ulong given = settings.Threads.GetValueOrDefault();
        ulong variable = given > 0 ? 0 : ReadVariable(environment);
        if (settings.Sort is not null || isOneFile)
        {
            return new ThreadChoice(1, null, string.Empty);
        }

        if (given > 0)
        {
            return new ThreadChoice(given, LogSource.ThreadsFromOption, "using thread count {0} from CLI");
        }

        return variable > 0
            ? new ThreadChoice(variable, LogSource.ThreadsFromVariable, "using thread count {0} from RIPGREP_THREADS environment variable")
            : new ThreadChoice((ulong)Math.Min(environment.ProcessorCount, MostByDefault), LogSource.ThreadsByDefault, "using default thread count heuristic: {0} threads");
    }

    private static void Log(RipgrepLog log, ThreadChoice choice)
    {
        string number = choice.Number.ToString(CultureInfo.InvariantCulture);
        if (choice.Source is not null)
        {
            log.Write(choice.Source, choice.Reason.Replace("{0}", number, StringComparison.Ordinal));
        }

        log.Write(LogSource.Threads, $"using {number} thread(s)");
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

    /// <summary>A number of threads and what gave it.</summary>
    /// <param name="Number">The number.</param>
    /// <param name="Source">Where rg tells what gave it; null when it says nothing.</param>
    /// <param name="Reason">What it says, with <c>{0}</c> for the number.</param>
    private readonly record struct ThreadChoice(ulong Number, LogSource? Source, string Reason);
}
