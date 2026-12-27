namespace Snip.Eza.Git.Configuration;

/// <summary>The files outside a repository that change how it is read.</summary>
/// <param name="ExcludesFile">The full path of git's global excludes file, or <see langword="null"/> for none.</param>
/// <param name="ConfigurationFiles">The full paths of the system's and the user's configuration files, the first overridden by the next; a missing one is passed over.</param>
public sealed record GitUserFiles(string? ExcludesFile, IReadOnlyList<string> ConfigurationFiles)
{
    /// <summary>Gets the home directory a <c>~</c> in those files stands for, or <see langword="null"/> when it is not known.</summary>
    public string? HomeDirectory { get; init; }

    /// <summary>Gets no files at all.</summary>
    public static GitUserFiles None { get; } = new(null, []);
}
