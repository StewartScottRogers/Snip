using Snip.Command.Abstractions;
using Snip.Eza.Options;

namespace Snip.Eza.Settings;

/// <summary>
/// The eza options <c>snip list</c> takes but does not do yet. Given one, it says so on standard error and exits 2 rather
/// than print something eza would not, so nothing is described as working before it does.
/// </summary>
internal static class EzaUnportedOptions
{
    private static readonly (Func<EzaOptions, bool> Given, string Name)[] Options =
    [
        (options => options.Code is not null, "--code"),
        (options => options.Loc is not null, "--loc"),
        (options => options.Git, "--git"),
        (options => options.GitRepos, "--git-repos"),
        (options => options.GitReposNoStatus, "--git-repos-no-status"),
        (options => options.GitIgnore, "--git-ignore"),
        (options => options.TotalSize, "--total-size"),
        (options => options.Mounts, "--mounts"),
        (options => options.Extended, "--extended"),
        (options => options.Dereference, "--dereference"),
        (options => options.SmartGroup, "--smart-group"),
        (options => options.ShortNix, "--short-nix"),
    ];

    /// <summary>Returns the first option given that is not yet ported.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>Its long name, or <see langword="null"/> when every option given is ported.</returns>
    public static string? FirstGiven(EzaOptions options) => Options.FirstOrDefault(option => option.Given(options)).Name;

    /// <summary>Writes the message for an option not yet ported.</summary>
    /// <param name="name">The option's long name.</param>
    /// <param name="error">Standard error.</param>
    /// <returns><see cref="SnipExitCodes.UsageError"/>.</returns>
    public static int Report(string name, TextWriter error)
    {
        error.Write($"snip list: {name} is not yet ported from eza.\n");
        return SnipExitCodes.UsageError;
    }
}
