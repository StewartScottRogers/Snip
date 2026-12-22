using Snip.Globset;

namespace Snip.Ripgrep.Searcher.Preprocessing;

/// <summary>
/// Which files <c>--pre</c> runs on, as ripgrep's <c>--pre-glob</c> override globs decide: with no glob, every file; otherwise
/// the last glob matching the path decides, a <c>!</c> glob excluding the file and any other including it, and a file no glob
/// matches is included only when every glob is a <c>!</c> glob. A glob without a <c>/</c> matches the file name at any depth.
/// A glob that is empty but for a <c>!</c> and a leading <c>/</c> adds nothing, so with only such globs every file is included.
/// </summary>
internal sealed class PreprocessorGlobs
{
    private readonly List<(GitignoreGlob Glob, bool Excludes)> globs = [];
    private readonly string root;

    /// <summary>Parses the globs.</summary>
    /// <param name="patterns">The <c>--pre-glob</c> values, in order.</param>
    /// <param name="workingDirectory">The directory the globs are anchored to: ripgrep's current directory.</param>
    /// <exception cref="GlobSyntaxException">A glob is not valid.</exception>
    public PreprocessorGlobs(IReadOnlyList<string> patterns, string workingDirectory)
    {
        root = Normalized(workingDirectory).TrimEnd('/') + "/";
        foreach (string pattern in patterns)
        {
            bool excludes = pattern.StartsWith('!');
            GitignoreGlob glob = GitignoreGlob.Parse(excludes ? pattern[1..] : pattern, rules: GlobRules.Ripgrep16);
            if (!glob.IsBlank)
            {
                globs.Add((glob, excludes));
            }
        }
    }

    /// <summary>Whether <c>--pre</c> runs on <paramref name="path"/>.</summary>
    /// <param name="path">The file, as the search names it.</param>
    /// <returns>True when the preprocessor runs on the file.</returns>
    public bool Selects(string path)
    {
        if (globs.Count == 0)
        {
            return true;
        }

        string relative = Relative(Normalized(path));
        int last = globs.FindLastIndex(entry => entry.Glob.IsMatch(relative, isDirectory: false));
        return last < 0 ? globs.TrueForAll(entry => entry.Excludes) : !globs[last].Excludes;
    }

    private static string Normalized(string path) => path.Replace(Path.DirectorySeparatorChar, '/');

    private string Relative(string path)
    {
        if (path.StartsWith("./", StringComparison.Ordinal))
        {
            return path[2..];
        }

        return path.StartsWith(root, StringComparison.Ordinal) ? path[root.Length..] : path;
    }
}
