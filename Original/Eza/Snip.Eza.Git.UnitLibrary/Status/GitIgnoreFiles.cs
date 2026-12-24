using System.Text;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Ignore;

namespace Snip.Eza.Git.Status;

/// <summary>
/// Shows <see cref="IgnoreDirectory"/> the ignore files of one repository: only its top is a repository, so a nested one's
/// <c>.git</c> does not end the rules from above, <c>info/exclude</c> is the common directory's, and each file holds only the
/// lines that count (<see cref="EffectiveIgnoreLines"/>). A file that is no regular one, or longer than any real one, holds none.
/// </summary>
internal sealed class GitIgnoreFiles : IIgnoreFileSystem
{
    private const long MaximumLength = 16 << 20;
    private static readonly string ExcludeEnding = Path.Join(".git", "info", "exclude");
    private readonly string topGit;
    private readonly string topExclude;
    private readonly string realExclude;
    private readonly bool ignoresCase;

    /// <summary>Initializes a new instance of the <see cref="GitIgnoreFiles"/> class.</summary>
    /// <param name="workTreeDirectory">The full path of the top of the working tree.</param>
    /// <param name="location">The repository.</param>
    /// <param name="ignoresCase">Whether letters match in either case.</param>
    public GitIgnoreFiles(string workTreeDirectory, GitRepositoryLocation location, bool ignoresCase)
    {
        topGit = Path.Join(workTreeDirectory, ".git");
        topExclude = Path.Join(topGit, "info", "exclude");
        realExclude = Path.Join(location.CommonDirectory, "info", "exclude");
        this.ignoresCase = ignoresCase;
    }

    /// <inheritdoc/>
    public bool Exists(string path) => path == topGit;

    /// <inheritdoc/>
    public byte[]? ReadFile(string path)
    {
        if (path != topExclude && (Path.GetFileName(path) == ".git" || path.EndsWith(ExcludeEnding, StringComparison.Ordinal)))
        {
            return null;
        }

        try
        {
            byte[] content = GitFileReader.Read(path == topExclude ? realExclude : path, MaximumLength) ?? [];
            return EffectiveIgnoreLines.Of(AsUtf8(content), ignoresCase);
        }
        catch (InvalidDataException)
        {
            return null;
        }
    }


    // A name on disk that is not UTF-8 reads as holding U+FFFD, so a pattern for it must too.
    private static byte[] AsUtf8(byte[] content) => Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(content));
}
