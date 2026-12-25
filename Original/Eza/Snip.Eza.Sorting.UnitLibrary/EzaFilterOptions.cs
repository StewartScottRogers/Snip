namespace Snip.Eza.Sorting;

/// <summary>eza's filtering options, as the command line set them.</summary>
public sealed record EzaFilterOptions
{
    /// <summary>Gets which hidden entries to list (<c>-a</c>, <c>-aa</c>, <c>-A</c>).</summary>
    public DotFileVisibility DotFiles { get; init; }

    /// <summary>Gets a value indicating whether a directory argument is listed itself, not its contents (<c>-d</c>).</summary>
    public bool TreatDirectoriesAsFiles { get; init; }

    /// <summary>Gets a value indicating whether only directories are listed (<c>-D</c>).</summary>
    public bool OnlyDirectories { get; init; }

    /// <summary>Gets a value indicating whether only files are listed (<c>-f</c>).</summary>
    public bool OnlyFiles { get; init; }

    /// <summary>Gets a value indicating whether <c>-D</c> and <c>-f</c> keep symbolic links to what they list (<c>--show-symlinks</c>).</summary>
    public bool ShowSymlinks { get; init; }

    /// <summary>
    /// Gets a value indicating whether symbolic links are left out (<c>--no-symlinks</c>); beside <c>-f</c> or <c>--show-symlinks</c>
    /// everything is listed instead.
    /// </summary>
    public bool NoSymlinks { get; init; }

    /// <summary>Gets a value indicating whether the listing goes into the directories it finds (<c>-R</c>, or a tree).</summary>
    public bool EntersDirectories { get; init; }

    /// <summary>Gets the patterns of names to leave out (<c>-I</c>).</summary>
    public IReadOnlyList<IgnoreGlob> IgnoreGlobs { get; init; } = [];

    /// <summary>Gets a value indicating whether entries git ignores are left out (<c>--git-ignore</c>).</summary>
    public bool GitIgnore { get; init; }
}
