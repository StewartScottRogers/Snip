using Snip.Fd.Options;
using Snip.Globset;
using Snip.Walk;

namespace Snip.Fd;

/// <summary>
/// The entries <c>-E</c>/<c>--exclude</c> and <c>--ignore-contain</c> take out of a search, with all below them. Both override
/// every ignore file and every hidden-file switch, and neither applies to a link to nothing under <c>-L</c> (measured).
/// </summary>
internal sealed class FdEntryExclusions
{
    private const string CurrentDirectoryPrefix = "./";

    private readonly IReadOnlyList<GitignoreGlob> globs;
    private readonly IReadOnlyList<string> markerNames;
    private readonly Func<string, bool> exists;
    private readonly string globRoot;
    private readonly bool isWindows;

    private FdEntryExclusions(IReadOnlyList<GitignoreGlob> globs, IReadOnlyList<string> markerNames, Func<string, bool> exists, string globRoot, bool isWindows)
    {
        this.globs = globs;
        this.markerNames = markerNames;
        this.exists = exists;
        this.globRoot = globRoot;
        this.isWindows = isWindows;
    }

    /// <summary>Gets the exclusions of a search that asks for none.</summary>
    public static FdEntryExclusions None { get; } = new([], [], Path.Exists, string.Empty, isWindows: false);

    /// <summary>Reads the <c>-E</c> globs and takes the <c>--ignore-contain</c> names.</summary>
    /// <param name="options">The parsed command line.</param>
    /// <param name="firstRoot">The first search root as results show it, which fd matches anchored globs from, also below the other roots.</param>
    /// <param name="exists">Whether a full path leads to something once links are followed.</param>
    /// <param name="isWindows">Whether the paths are those of Windows.</param>
    /// <param name="refusal">fd's line for the first glob that does not parse, or <see langword="null"/>.</param>
    /// <returns>The exclusions, or <see langword="null"/> when a glob does not parse.</returns>
    public static FdEntryExclusions? Read(FdOptions options, string firstRoot, Func<string, bool> exists, bool isWindows, out string? refusal)
    {
        List<GitignoreGlob> globs = [];
        foreach (string pattern in options.Excludes)
        {
            // fd reads each as the ignore-file line "!pattern", whose trailing blanks go unless the last one is escaped.
            string line = "!" + pattern;
            line = line.EndsWith("\\ ", StringComparison.Ordinal) ? line : line.TrimEnd();
            try
            {
                globs.Add(ParseGlob(line[1..], isWindows));
            }
            catch (GlobSyntaxException exception)
            {
                refusal = FdWalkErrorText.ErrorLine($"Malformed exclude pattern: {FdGlobErrorText.Describe(line, exception)}");
                return null;
            }
        }

        refusal = null;
        return new(globs, options.IgnoreContain, exists, WithoutCurrentDirectory(firstRoot), isWindows);
    }

    /// <summary>Whether the walk's entry is left out, with all below it.</summary>
    /// <param name="entry">The entry, its path as results show it.</param>
    public bool LeavesOut(WalkEntry entry) => Excludes(entry.Path, entry.IsDirectory) || (entry.IsDirectory && HoldsMarker(entry.FullPath));

    /// <summary>Whether a <c>-E</c> glob matches the entry.</summary>
    /// <param name="path">The entry's path as results show it.</param>
    /// <param name="isDirectory">Whether it is a directory.</param>
    public bool Excludes(string path, bool isDirectory)
    {
        if (globs.Count == 0)
        {
            return false;
        }

        string matched = PathMatched(path);
        return globs.Any(glob => glob.IsMatch(matched, isDirectory));
    }

    /// <summary>Whether a directory holds an entry that <c>--ignore-contain</c> names.</summary>
    /// <param name="directory">The directory's full path.</param>
    public bool HoldsMarker(string directory) =>
        markerNames.Count > 0 && markerNames.Any(name => exists(Below(directory, name)));

    // Windows reads an exact path (\\?\) as written, so a name is given its separators, and one with . or .. joins the plain path.
    private string Below(string directory, string name)
    {
        if (!isWindows)
        {
            return Path.Combine(directory, name);
        }

        bool isDotted = name.Split('/', '\\').Any(part => part is "." or "..");
        return Path.Combine(isDotted ? directory : ListedPath.OfFolder(directory), name.Replace('/', '\\'));
    }

    // Unlike an ignore file, a -E glob with an unclosed "[" is an error, so it is read strictly first.
    private static GitignoreGlob ParseGlob(string pattern, bool isWindows)
    {
        _ = Glob.Parse(pattern, new GlobOptions { LiteralSeparator = true, BackslashIsSeparatorBesideDoubleStar = isWindows });
        return GitignoreGlob.Parse(pattern, backslashIsSeparatorBesideDoubleStar: isWindows);
    }

    private static string WithoutCurrentDirectory(string path) =>
        path.StartsWith(CurrentDirectoryPrefix, StringComparison.Ordinal) ? path[CurrentDirectoryPrefix.Length..] : path;

    // As the ignore crate does it: a leading "./" goes, then the first root's text, compared as text, and one separator.
    private string PathMatched(string path)
    {
        string matched = WithoutCurrentDirectory(path);
        matched = StartsWithRootText(matched) ? WithoutRootText(matched) : matched;
        return isWindows ? matched.Replace('\\', '/') : matched;
    }

    // A bare file name is left whole, and so is every path when the root is ".".
    private bool StartsWithRootText(string path) =>
        globRoot != "." && path.AsSpan().IndexOfAny(Separators) >= 0 && path.StartsWith(globRoot, StringComparison.Ordinal);

    private string WithoutRootText(string path)
    {
        ReadOnlySpan<char> rest = path.AsSpan(globRoot.Length);
        return new string(rest.Length > 0 && Separators.Contains(rest[0]) ? rest[1..] : rest);
    }

    private ReadOnlySpan<char> Separators => isWindows ? "/\\" : "/";
}
