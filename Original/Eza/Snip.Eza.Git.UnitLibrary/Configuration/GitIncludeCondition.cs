using System.Text.RegularExpressions;
using Snip.Eza.Git.Files;
using Snip.Eza.Git.Objects;
using Snip.Globset;
using Snip.Ignore;

namespace Snip.Eza.Git.Configuration;

/// <summary>
/// Tells whether the condition of an <c>includeIf</c> section holds for a repository, as measured on eza 0.23.5. It knows
/// <c>gitdir:</c>, <c>gitdir/i:</c> and <c>onbranch:</c>; any other condition, and every one outside a repository, does not hold.
/// </summary>
/// <param name="repository">The repository the configuration is read for, or <see langword="null"/> when there is none.</param>
/// <param name="home">The home directory a <c>~/</c> of a pattern stands for, or <see langword="null"/> when it is not known.</param>
internal sealed partial class GitIncludeCondition(GitRepositoryLocation? repository, string? home)
{
    private const string GitDirectoryCondition = "gitdir:";
    private const string GitDirectoryAnyCaseCondition = "gitdir/i:";
    private const string BranchCondition = "onbranch:";
    private const string BranchHead = "ref: refs/heads/";

    // As long as the longest path read from a repository; a longer pattern would only cost time.
    private const int MaximumPatternLength = 4096;

    /// <summary>Returns whether a condition holds.</summary>
    /// <param name="condition">The subsection's name, such as <c>onbranch:main</c>.</param>
    /// <param name="configurationFile">The full path of the file the section is in, where a <c>./</c> of a pattern starts.</param>
    /// <returns><see langword="true"/> when the section's files are to be included.</returns>
    public bool Holds(string condition, string configurationFile)
    {
        if (repository is null)
        {
            return false;
        }

        if (condition.StartsWith(GitDirectoryCondition, StringComparison.Ordinal))
        {
            return IsGitDirectory(condition[GitDirectoryCondition.Length..], configurationFile, ignoresCase: false);
        }

        if (condition.StartsWith(GitDirectoryAnyCaseCondition, StringComparison.Ordinal))
        {
            return IsGitDirectory(condition[GitDirectoryAnyCaseCondition.Length..], configurationFile, ignoresCase: true);
        }

        return condition.StartsWith(BranchCondition, StringComparison.Ordinal) && IsOnBranch(condition[BranchCondition.Length..]);
    }

    private static string WithSlashes(string path) => path.Replace(Path.DirectorySeparatorChar, '/');

    // A pattern that ends in "/" stands for all that is below the folder or the branches it names.
    private static bool Matches(string pattern, string text, bool ignoresCase)
    {
        string whole = pattern.EndsWith('/') ? pattern + "**" : pattern;
        GlobOptions options = new() { CaseInsensitive = ignoresCase, LiteralSeparator = true, Rules = GlobRules.Ripgrep16 };
        try
        {
            // git's patterns have no {a,b}, so a brace is an ordinary character.
            return Glob.Parse(BraceOrElementHoldingOne().Replace(whole, match => match.Value is "{" or "}" ? "\\" + match.Value : match.Value), options).IsMatch(text);
        }
        catch (GlobSyntaxException)
        {
            return false;
        }
    }

    // An escaped character or a class is taken whole, so that only a brace outside both is matched alone.
    [GeneratedRegex(@"\\.|\[[!^]?\]?[^\]]*\]|[{}]", RegexOptions.NonBacktracking)]
    private static partial Regex BraceOrElementHoldingOne();

    private bool IsGitDirectory(string pattern, string configurationFile, bool ignoresCase) =>
        pattern.Length is > 0 and <= MaximumPatternLength
        && Matches(Anchored(pattern, configurationFile), GitDirectoryOnDisk(), ignoresCase);

    // "./" starts in the folder of the file, "~/" in the home directory, and any other relative pattern at any depth.
    private string Anchored(string pattern, string configurationFile)
    {
        if (pattern.StartsWith("./", StringComparison.Ordinal))
        {
            return WithSlashes(Path.GetDirectoryName(configurationFile)!) + pattern[1..];
        }

        string expanded = GitConfiguration.ExpandHome(pattern, home is null ? null : WithSlashes(home));
        return Path.IsPathFullyQualified(expanded) ? expanded : "**/" + expanded.TrimStart('/');
    }

    // With links followed and, on Windows, each name in the letter case it has on disk.
    private string GitDirectoryOnDisk()
    {
        string directory = repository!.GitDirectory;
        string real = new DiskIgnoreFileSystem().FindRealPath(directory) ?? directory;
        return WithSlashes(real.Replace(@"\\?\UNC\", @"\\", StringComparison.Ordinal).Replace(@"\\?\", string.Empty, StringComparison.Ordinal));
    }

    // A HEAD that is detached, names no branch or cannot be read is on none.
    private bool IsOnBranch(string pattern)
    {
        if (pattern.Length is 0 or > MaximumPatternLength)
        {
            return false;
        }

        try
        {
            string head = GitFileReader.ReadSmallText(Path.Join(repository!.GitDirectory, "HEAD")) ?? string.Empty;
            return head.StartsWith(BranchHead, StringComparison.Ordinal) && Matches(pattern, head[BranchHead.Length..].TrimEnd(), ignoresCase: false);
        }
        catch (Exception exception) when (GitUnreadable.Is(exception))
        {
            return false;
        }
    }
}
