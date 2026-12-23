using Snip.Eza.Git.Objects;
using Snip.Ignore;

namespace Snip.Eza.Code.Walking;

/// <summary>
/// Shows <see cref="IgnoreDirectory"/> a repository whose top is above every drive, with the ignore files of the real
/// one's top and no others, so that its patterns are matched against absolute paths as eza's Windows build matches them.
/// </summary>
internal sealed class TopOnlyIgnoreFileSystem : IIgnoreFileSystem
{
    private readonly DiskIgnoreFileSystem disk = new();
    private readonly Dictionary<string, string> realPaths = new(StringComparer.Ordinal);

    /// <summary>Initialises the view of one repository.</summary>
    /// <param name="repository">The repository.</param>
    /// <param name="globalExcludesFile">The full path of git's global excludes file, or <see langword="null"/>.</param>
    public TopOnlyIgnoreFileSystem(GitRepositoryLocation repository, string? globalExcludesFile)
    {
        realPaths[Path.Join(Root, ".git")] = repository.GitDirectory;
        realPaths[Path.Join(Root, ".gitignore")] = Path.Join(repository.WorkTreeDirectory, ".gitignore");
        realPaths[Path.Join(Root, ".git", "info", "exclude")] = Path.Join(repository.CommonDirectory, "info", "exclude");
        if (globalExcludesFile is not null)
        {
            realPaths[globalExcludesFile] = globalExcludesFile;
        }
    }

    /// <summary>Gets the pretended top: a path that names nothing on disk.</summary>
    public static string Root { get; } = Path.GetFullPath("/snip-above-every-drive");

    /// <inheritdoc/>
    public bool Exists(string path) => realPaths.TryGetValue(path, out string? real) && disk.Exists(real);

    /// <inheritdoc/>
    public byte[]? ReadFile(string path) => realPaths.TryGetValue(path, out string? real) ? disk.ReadFile(real) : null;
}
