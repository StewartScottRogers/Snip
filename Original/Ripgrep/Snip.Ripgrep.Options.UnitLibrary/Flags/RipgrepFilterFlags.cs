using static Snip.Ripgrep.Options.Flags.RipgrepFlag;

namespace Snip.Ripgrep.Options.Flags;

/// <summary>ripgrep's Filter flags, as <c>rg --help</c> groups them, with their negations.</summary>
internal static class RipgrepFilterFlags
{
    /// <summary>The flags.</summary>
    public static IReadOnlyList<RipgrepFlag> All { get; } =
    [
        Switch("binary", null, s => s with { Binary = true, Text = false }),
        Switch("no-binary", null, s => s with { Binary = false, Text = false }),
        Switch("follow", 'L', s => s with { Follow = true }),
        Switch("no-follow", null, s => s with { Follow = false }),
        Valued("glob", 'g', (s, v) => s with { Globs = [.. s.Globs, v] }),
        Valued("glob-not", 'G', (s, v) => s with { Globs = [.. s.Globs, "!" + v] }),
        Switch("glob-case-insensitive", null, s => s with { GlobCaseInsensitive = true }),
        Switch("no-glob-case-insensitive", null, s => s with { GlobCaseInsensitive = false }),
        Switch("hidden", '.', s => s with { Hidden = true }),
        Switch("no-hidden", null, s => s with { Hidden = false }),
        Valued("iglob", null, (s, v) => s with { CaseInsensitiveGlobs = [.. s.CaseInsensitiveGlobs, v] }),
        Valued("ignore-file", null, (s, v) => s with { IgnoreFiles = [.. s.IgnoreFiles, v] }),
        Switch("ignore-file-case-insensitive", null, s => s with { IgnoreFileCaseInsensitive = true }),
        Switch("no-ignore-file-case-insensitive", null, s => s with { IgnoreFileCaseInsensitive = false }),
        Valued("max-depth", 'd', (s, v) => s with { MaxDepth = RipgrepValueParsers.Number(v) }),
        Valued("max-filesize", null, (s, v) => s with { MaxFilesize = RipgrepValueParsers.Size(v) }),
        Switch("no-ignore", null, s => SetNoIgnore(s, true)),
        Switch("ignore", null, s => SetNoIgnore(s, false)),
        Switch("no-ignore-dot", null, s => s with { NoIgnoreDot = true }),
        Switch("ignore-dot", null, s => s with { NoIgnoreDot = false }),
        Switch("no-ignore-exclude", null, s => s with { NoIgnoreExclude = true }),
        Switch("ignore-exclude", null, s => s with { NoIgnoreExclude = false }),
        Switch("no-ignore-files", null, s => s with { NoIgnoreFiles = true }),
        Switch("ignore-files", null, s => s with { NoIgnoreFiles = false }),
        Switch("no-ignore-global", null, s => s with { NoIgnoreGlobal = true }),
        Switch("ignore-global", null, s => s with { NoIgnoreGlobal = false }),
        Switch("no-ignore-parent", null, s => s with { NoIgnoreParent = true }),
        Switch("ignore-parent", null, s => s with { NoIgnoreParent = false }),
        Switch("no-ignore-vcs", null, s => s with { NoIgnoreVcs = true }),
        Switch("ignore-vcs", null, s => s with { NoIgnoreVcs = false }),
        Switch("no-require-git", null, s => s with { NoRequireGit = true }),
        Switch("require-git", null, s => s with { NoRequireGit = false }),
        Switch("one-file-system", null, s => s with { OneFileSystem = true }),
        Switch("no-one-file-system", null, s => s with { OneFileSystem = false }),
        Valued("type", 't', (s, v) => s with { TypeChanges = [.. s.TypeChanges, new(RipgrepTypeChangeKind.Select, v)] }),
        Valued("type-not", 'T', (s, v) => s with { TypeChanges = [.. s.TypeChanges, new(RipgrepTypeChangeKind.Negate, v)] }),
        Valued("type-add", null, (s, v) => s with { TypeChanges = [.. s.TypeChanges, new(RipgrepTypeChangeKind.Add, v)] }),
        Valued("type-clear", null, (s, v) => s with { TypeChanges = [.. s.TypeChanges, new(RipgrepTypeChangeKind.Clear, v)] }),
        Switch("unrestricted", 'u', Unrestrict),
    ];

    /// <summary>One more <c>-u</c>: the first is <c>--no-ignore</c>, the second <c>--hidden</c>, the third <c>--binary</c>.</summary>
    private static RipgrepSettings Unrestrict(RipgrepSettings settings) => settings.Unrestricted switch
    {
        0 => SetNoIgnore(settings, true) with { Unrestricted = 1 },
        1 => settings with { Unrestricted = 2, Hidden = true },
        2 => settings with { Unrestricted = 3, Binary = true, Text = false },
        _ => throw new RipgrepCommandLineException("error parsing flag -u: flag can only be repeated up to 3 times"),
    };

    // --no-ignore is short for these five, so a later --ignore-vcs, say, undoes only its own; --no-ignore-files stands apart.
    private static RipgrepSettings SetNoIgnore(RipgrepSettings settings, bool value) => settings with
    {
        NoIgnoreDot = value,
        NoIgnoreExclude = value,
        NoIgnoreGlobal = value,
        NoIgnoreParent = value,
        NoIgnoreVcs = value,
    };
}
