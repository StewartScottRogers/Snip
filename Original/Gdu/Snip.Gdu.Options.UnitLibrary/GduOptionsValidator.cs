namespace Snip.Gdu.Options;

/// <summary>
/// gdu's <c>validate</c> (<c>cmd/gdu/app/settings.go</c>): rejects options that contradict each
/// other or lack another one, before anything is scanned. Checking that the <c>--db</c> file
/// exists is the caller's.
/// </summary>
public static class GduOptionsValidator
{
    private static readonly (string First, string Second, Func<GduOptions, bool> Set)[] Conflicts =
    [
        ("--no-prefix", "--si", o => o.NoPrefix && o.Si),
        ("--interactive", "--non-interactive", o => o.Interactive && o.NonInteractive),
        ("--sequential", "--db", o => o.Sequential && o.Db.Length > 0),
        ("--web", "--output-file", o => o.Web && o.OutputFile.Length > 0),
        ("--web", "--show-disks", o => o.Web && o.ShowDisks),
        ("--input-file", "--read-from-storage", o => o.InputFile.Length > 0 && o.ReadFromStorage),
        ("--show-disks", "--input-file", o => o.ShowDisks && o.InputFile.Length > 0),
        ("--show-disks", "--read-from-storage", o => o.ShowDisks && o.ReadFromStorage),
        ("--output-file", "--show-disks", o => o.OutputFile.Length > 0 && o.ShowDisks),
        ("--output-file", "--input-file", o => o.OutputFile.Length > 0 && o.InputFile.Length > 0),
    ];

    /// <summary>Returns gdu's error message for the first rule <paramref name="options"/> breaks, else null.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="pathCount">How many distinct directories are scanned.</param>
    public static string? Validate(GduOptions options, int pathCount)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (options.MinSize < 0)
        {
            return "--min-size must be non-negative";
        }

        foreach ((string first, string second, Func<GduOptions, bool> set) in Conflicts)
        {
            if (set(options))
            {
                return $"{first} and {second} cannot be used at once";
            }
        }

        return RequiredCompanion(options) ?? (pathCount > 1 ? MultiPathError(options) : null);
    }

    private static string? RequiredCompanion(GduOptions options)
    {
        if (options.OutputAttrs.Length > 0 && options.OutputFile.Length == 0)
        {
            return "--output-attrs requires --output-file";
        }

        return options.ReadFromStorage && options.Db.Length == 0 ? "--read-from-storage requires --db" : null;
    }

    private static string? MultiPathError(GduOptions options)
    {
        if (options.OutputFile.Length > 0)
        {
            return "--output-file accepts only one directory to scan";
        }

        return options.Db.Length > 0 ? "--db accepts only one directory to scan" : null;
    }
}
