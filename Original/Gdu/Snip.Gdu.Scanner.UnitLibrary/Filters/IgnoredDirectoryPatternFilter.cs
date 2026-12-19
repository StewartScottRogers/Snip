using System.Text.RegularExpressions;
using Snip.Gdu.Scanner.Filters.GoRegex;

namespace Snip.Gdu.Scanner.Filters;

/// <summary>gdu's <c>--ignore-dirs-pattern</c> (<c>-I</c>), <c>--ignore-from</c> (<c>-X</c>) and <c>--ignore-from-gitignore</c> (<c>-G</c>): leaves out the directories whose whole path one of the patterns matches.</summary>
public sealed class IgnoredDirectoryPatternFilter : IScanFilter
{
    private readonly Regex _pattern;

    private IgnoredDirectoryPatternFilter(Regex pattern) => _pattern = pattern;

    /// <summary>Builds the filter from the three sources combined, as gdu's <c>IgnorePattern</c> does.</summary>
    /// <param name="patterns">Regular expressions (<c>-I</c>), each also matched in its absolute or relative spelling.</param>
    /// <param name="ignoreFile">A file of regular expressions, one per line (<c>-X</c>), or empty for none.</param>
    /// <param name="gitignoreFile">A file in <c>.gitignore</c> syntax (<c>-G</c>), or empty for none.</param>
    /// <param name="scanRoots">The scan's absolute roots, which a <c>.gitignore</c> pattern's leading <c>/</c> anchors at.</param>
    /// <param name="fileSystem">The file system whose current directory and platform decide each pattern's twin and the error texts.</param>
    /// <returns>The filter, or <see langword="null"/> when there is no pattern.</returns>
    /// <exception cref="ScanFilterException">A file cannot be read or a pattern is not valid.</exception>
    public static IgnoredDirectoryPatternFilter? Create(
        IReadOnlyList<string> patterns,
        string ignoreFile,
        string gitignoreFile,
        IReadOnlyList<string> scanRoots,
        IScanFileSystem fileSystem)
    {
        ArgumentNullException.ThrowIfNull(patterns);
        ArgumentNullException.ThrowIfNull(ignoreFile);
        ArgumentNullException.ThrowIfNull(gitignoreFile);
        ArgumentNullException.ThrowIfNull(scanRoots);
        ArgumentNullException.ThrowIfNull(fileSystem);
        List<string> fragments = RegexFragments(patterns, fileSystem);
        if (ignoreFile.Length > 0)
        {
            fragments.AddRange(RegexFragments(FromIgnoreFile(ignoreFile, fileSystem.IsWindows), fileSystem));
        }

        List<string> gitignoreFragments = gitignoreFile.Length > 0 ? FromGitignoreFile(gitignoreFile, scanRoots, fileSystem.IsWindows) : [];
        List<string> anchored = [.. new[] { fragments, gitignoreFragments }
            .Where(group => group.Count > 0)
            .Select(group => Translate($"^(?:{string.Join('|', group)})$"))];
        return anchored.Count == 0 ? null : new(new Regex(string.Join('|', anchored), RegexOptions.CultureInvariant));
    }

    /// <inheritdoc/>
    public bool IncludesDirectory(ScanEntry directory)
    {
        ArgumentNullException.ThrowIfNull(directory);
        return !_pattern.IsMatch(directory.FullPath);
    }

    /// <inheritdoc/>
    public bool IncludesFile(ScanEntry file) => true;

    private static List<string> RegexFragments(IReadOnlyList<string> patterns, IScanFileSystem fileSystem)
    {
        List<string> fragments = [];
        foreach (string pattern in patterns)
        {
            _ = Translate(pattern);
            fragments.Add($"({pattern})");
            if (GoPathTwin.Of(pattern, fileSystem) is string twin)
            {
                fragments.Add($"(?:{twin.Replace(@"\", @"\\", StringComparison.Ordinal)})");
            }
        }

        return fragments;
    }

    private static List<string> FromIgnoreFile(string ignoreFile, bool windows)
    {
        List<string> patterns = [];
        foreach ((int number, string pattern) in IgnoreFileLines.Read(ignoreFile, windows))
        {
            if (!TryTranslate(pattern, out _, out string reason))
            {
                throw new ScanFilterException($"invalid pattern {GoQuote(pattern)} on line {number} of {ignoreFile}: {reason}");
            }

            patterns.Add(pattern);
        }

        return patterns;
    }

    private static List<string> FromGitignoreFile(string gitignoreFile, IReadOnlyList<string> scanRoots, bool windows)
    {
        List<string> fragments = [];
        foreach ((int number, string pattern) in IgnoreFileLines.Read(gitignoreFile, windows))
        {
            if (pattern.StartsWith('!'))
            {
                throw new ScanFilterException(
                    $"negated pattern {GoQuote(pattern)} on line {number} of {gitignoreFile} is not supported: gdu prunes whole directories, so an already ignored directory cannot be un-ignored; remove the line or drop the pattern it negates");
            }

            try
            {
                fragments.Add(GitignorePatternTranslation.Translate(pattern, scanRoots));
            }
            catch (Exception failure) when (failure is ArgumentException or NotSupportedException)
            {
                throw new ScanFilterException($"invalid pattern {GoQuote(pattern)} on line {number} of {gitignoreFile}: {failure.Message}", failure);
            }
        }

        return fragments;
    }

    private static string Translate(string pattern) =>
        TryTranslate(pattern, out string translated, out string reason) ? translated : throw new ScanFilterException(reason);

    private static bool TryTranslate(string pattern, out string translated, out string reason)
    {
        try
        {
            translated = GoRegexTranslation.ToDotNet(pattern);
            reason = string.Empty;
            return true;
        }
        catch (Exception failure) when (failure is GoRegexSyntaxException or NotSupportedException)
        {
            translated = string.Empty;
            reason = failure.Message;
            return false;
        }
    }

    /// <summary>Quotes text as Go's <c>%q</c> does for printable text.</summary>
    /// <param name="text">The text.</param>
    /// <returns>The quoted text.</returns>
    internal static string GoQuote(string text) =>
        $"\"{text.Replace(@"\", @"\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)}\"";
}
