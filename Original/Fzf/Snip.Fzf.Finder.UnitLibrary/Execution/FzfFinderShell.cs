using Snip.Fzf.Options;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Finder.Execution;

/// <summary>The shell the finder runs every command through, and <c>FZF_DEFAULT_COMMAND</c> before it.</summary>
public static class FzfFinderShell
{
    /// <summary>Chooses the shell as fzf does: <c>--with-shell</c>, then <c>SHELL</c>, then the platform's own.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="isWindows">Whether Windows' rules apply.</param>
    /// <param name="readEnvironmentVariable">Reads <c>SHELL</c>.</param>
    /// <returns>The shell.</returns>
    public static FzfShell Choose(FzfOptions options, bool isWindows, Func<string, string?> readEnvironmentVariable)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(readEnvironmentVariable);
        return FzfShell.Choose(
            isWindows ? FzfPlatform.Windows : FzfPlatform.Unix,
            readEnvironmentVariable("SHELL"),
            options.InteractiveSettings.GetValueOrDefault("with-shell") ?? string.Empty);
    }
}
