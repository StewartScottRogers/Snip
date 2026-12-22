namespace Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

/// <summary>
/// csvkit 2.2.0's <c>_expand_args</c> (<c>csvkit/cli.py</c> lines 83-84 and 593-611): on Windows, whose shells
/// leave wildcards to the program, expands <c>~</c>, environment variables and wildcards in every argument.
/// </summary>
/// <param name="readEnvironmentVariable">Returns an environment variable's value, or <see langword="null"/> when it is unset.</param>
/// <param name="fileSystem">The file system wildcards are matched against.</param>
public sealed class WindowsArgumentExpander(Func<string, string?> readEnvironmentVariable, IArgumentFileSystem fileSystem)
{
    private readonly NtPathExpansion pathExpansion = new(readEnvironmentVariable ?? throw new ArgumentNullException(nameof(readEnvironmentVariable)));
    private readonly NtGlob glob = new(fileSystem ?? throw new ArgumentNullException(nameof(fileSystem)));

    /// <summary>
    /// Expands <paramref name="arguments"/>: each is replaced by the paths it matches, or, when it matches
    /// none, kept with its <c>~</c> and variables expanded.
    /// </summary>
    /// <param name="arguments">A tool's arguments.</param>
    /// <param name="isWindows">Whether the platform is Windows (<c>os.name == 'nt'</c>); elsewhere the shell has already expanded them.</param>
    /// <returns>The expanded arguments, or <paramref name="arguments"/> itself when not on Windows.</returns>
    public IReadOnlyList<string> Expand(IReadOnlyList<string> arguments, bool isWindows)
    {
        ArgumentNullException.ThrowIfNull(arguments);
        return isWindows ? [.. arguments.SelectMany(ExpandArgument)] : arguments;
    }

    private IReadOnlyList<string> ExpandArgument(string argument)
    {
        string expanded = pathExpansion.ExpandVariables(pathExpansion.ExpandUser(argument));
        IReadOnlyList<string> matches = glob.Match(expanded);
        return matches.Count > 0 ? matches : [expanded];
    }
}
