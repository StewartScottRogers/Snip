using System.Collections.Immutable;
using Snip.Fd.Filters;
using Snip.Output;

namespace Snip.Fd.Options;

/// <summary>An fd command line of the first slice, parsed: what fd 10.5.2 would search for and how.</summary>
public sealed record FdOptions
{
    /// <summary>The pattern, the first positional argument; <see langword="null"/> when none was given.</summary>
    public string? Pattern { get; init; }

    /// <summary>The search paths, every positional argument after the pattern or every <c>--search-path</c>, in order; fd refuses both together.</summary>
    public IReadOnlyList<string> SearchPaths { get; init; } = [];

    /// <summary><c>-C</c>/<c>--base-directory</c>: the folder the search starts in, which every relative path is read from; the last value given wins.</summary>
    public string? BaseDirectory { get; init; }

    /// <summary><c>-e</c>/<c>--extension</c> values, in the order given.</summary>
    public IReadOnlyList<string> Extensions { get; init; } = [];

    /// <summary><c>-t</c>/<c>--type</c> values, in the order given.</summary>
    public IReadOnlyList<FdFileType> FileTypes { get; init; } = [];

    /// <summary>
    /// <see langword="true"/> for <c>-H</c>/<c>--hidden</c>, <see langword="false"/> for <c>--no-hidden</c>, whichever was
    /// given last; <see langword="null"/> when neither was.
    /// </summary>
    public bool? HiddenGiven { get; init; }

    /// <summary>
    /// <see langword="true"/> for <c>-I</c>/<c>--no-ignore</c>, <see langword="false"/> for <c>--ignore</c>, whichever was
    /// given last; <see langword="null"/> when neither was.
    /// </summary>
    public bool? NoIgnoreGiven { get; init; }

    /// <summary><c>-u</c>/<c>--unrestricted</c>: as <c>-H -I</c>, but <c>--no-hidden</c> and <c>--ignore</c> win over it wherever they stand.</summary>
    public bool Unrestricted { get; init; }

    /// <summary>Whether hidden entries are searched too.</summary>
    public bool Hidden => HiddenGiven ?? Unrestricted;

    /// <summary>Whether entries that ignore files name are searched too.</summary>
    public bool NoIgnore => NoIgnoreGiven ?? Unrestricted;

    /// <summary><c>--no-ignore-vcs</c>: git's ignore files are not read; <c>--ignore-vcs</c> undoes it, and the last of them given wins.</summary>
    public bool NoIgnoreVcs { get; init; }

    /// <summary>
    /// <c>--no-require-git</c>: git's ignore files apply outside a repository too; <c>--require-git</c> undoes it, and the
    /// last of them given wins.
    /// </summary>
    public bool NoRequireGit { get; init; }

    /// <summary>
    /// <c>--no-ignore-parent</c>: ignore files above a search path are not read; <c>--ignore-parent</c> undoes it, and the
    /// last of them given wins.
    /// </summary>
    public bool NoIgnoreParent { get; init; }

    /// <summary><c>--no-global-ignore-file</c>: fd's own global ignore file is not read. Nothing undoes it.</summary>
    public bool NoGlobalIgnoreFile { get; init; }

    /// <summary><c>-d</c>/<c>--max-depth</c>: the deepest level to descend; the last value given wins.</summary>
    public ulong? MaxDepth { get; init; }

    /// <summary><c>--min-depth</c> and its alias <c>--mindepth</c>: the shallowest level whose entries are results; the last value given wins.</summary>
    public ulong? MinDepth { get; init; }

    /// <summary><c>--exact-depth</c>: the only level whose entries are results; the last value given wins. The parser refuses it beside the other two depths, as fd does.</summary>
    public ulong? ExactDepth { get; init; }

    /// <summary><c>-q</c>/<c>--quiet</c> and its alias <c>--has-results</c>: nothing is printed, and the exit code says whether anything was found.</summary>
    public bool Quiet { get; init; }

    /// <summary>
    /// <c>--max-results</c>, or 1 for <c>-1</c>; the last one given wins. 0 is no limit, as is <see langword="null"/>, when
    /// neither was given.
    /// </summary>
    public ulong? MaxResults { get; init; }

    /// <summary>How many results end the search: 1 with <see cref="Quiet"/>, else <see cref="MaxResults"/> unless that is 0; <see langword="null"/> for all.</summary>
    public ulong? ResultLimit => Quiet ? 1 : MaxResults is 0 ? null : MaxResults;

    /// <summary><c>--prune</c>: a directory that is a result is not searched.</summary>
    public bool Prune { get; init; }

    /// <summary><c>-E</c>/<c>--exclude</c>: globs whose matches are left out whatever else says, in the order given.</summary>
    public IReadOnlyList<string> Excludes { get; init; } = [];

    /// <summary><c>--ignore-file</c>: more ignore files, in the order given; a later one overrides an earlier one, and all rank below every other.</summary>
    public IReadOnlyList<string> IgnoreFiles { get; init; } = [];

    /// <summary><c>--ignore-contain</c>: names of entries whose directory is left out, the search roots too.</summary>
    public IReadOnlyList<string> IgnoreContain { get; init; } = [];

    /// <summary>
    /// <c>-L</c>/<c>--follow</c> and its alias <c>--dereference</c>: links are followed; <c>--no-follow</c> undoes it,
    /// and the last of them given wins.
    /// </summary>
    public bool Follow { get; init; }

    /// <summary><c>--show-errors</c>: paths the search could not read are reported.</summary>
    public bool ShowErrors { get; init; }

    /// <summary><c>--one-file-system</c> and its aliases <c>--mount</c> and <c>--xdev</c>: directories on another file system than their search path's are not entered.</summary>
    public bool OneFileSystem { get; init; }

    /// <summary><c>-a</c>/<c>--absolute-path</c>: results are printed as absolute paths; <c>--relative-path</c> undoes it, and the last of them given wins.</summary>
    public bool AbsolutePath { get; init; }

    /// <summary><c>-0</c>/<c>--print0</c>: each result ends in NUL instead of a newline.</summary>
    public bool NullSeparator { get; init; }

    /// <summary><c>-l</c>/<c>--list-details</c>: the results are listed by <c>ls</c> instead of printed.</summary>
    public bool ListDetails { get; init; }

    /// <summary>
    /// <c>--hyperlink</c> and its alias <c>--hyper</c>: whether each printed result links to its <c>file://</c> address; the last one
    /// given wins, and without a value it is <see cref="FdWhen.Auto"/>, where coloured results do. <see cref="FdWhen.Never"/> when not given.
    /// </summary>
    public FdWhen Hyperlink { get; init; } = FdWhen.Never;

    /// <summary><c>-g</c>/<c>--glob</c>: the patterns are globs, not regular expressions; <c>--regex</c> undoes it, and the last of them given wins.</summary>
    public bool Glob { get; init; }

    /// <summary><c>-F</c>/<c>--fixed-strings</c> and its alias <c>--literal</c>: the patterns are plain text to find anywhere. <c>--regex</c> does not undo it.</summary>
    public bool FixedStrings { get; init; }

    /// <summary><c>--exact</c>: the patterns are plain text that must be all there is. <c>--regex</c> does not undo it.</summary>
    public bool Exact { get; init; }

    /// <summary>How the patterns are read; the parser refuses two of <see cref="Glob"/>, <see cref="FixedStrings"/> and <see cref="Exact"/> together, as fd does.</summary>
    public PatternSyntax Syntax => (Glob, Exact, FixedStrings) switch
    {
        (true, _, _) => PatternSyntax.Glob,
        (_, true, _) => PatternSyntax.Exact,
        (_, _, true) => PatternSyntax.FixedString,
        _ => PatternSyntax.Regex,
    };

    /// <summary>
    /// <c>-s</c>/<c>--case-sensitive</c> or <c>-i</c>/<c>--ignore-case</c>, whichever was given last;
    /// <see cref="CaseMode.Smart"/>, fd's default, when neither was.
    /// </summary>
    public CaseMode CaseMode { get; init; } = CaseMode.Smart;

    /// <summary><c>--and</c>: more patterns an entry must match, in the order given.</summary>
    public ImmutableList<string> AndPatterns { get; init; } = [];

    /// <summary>Every pattern an entry must match, in fd's order: those of <c>--and</c>, then the first positional argument.</summary>
    public IReadOnlyList<string> Patterns => Pattern is null ? AndPatterns : [.. AndPatterns, Pattern];

    /// <summary><c>-p</c>/<c>--full-path</c>: the patterns are matched against the whole absolute path, not the file name.</summary>
    public bool FullPath { get; init; }

    /// <summary><c>-x</c>/<c>--exec</c> commands, one per occurrence, each its program and arguments.</summary>
    public IReadOnlyList<IReadOnlyList<string>> ExecCommands { get; init; } = [];

    /// <summary><c>-X</c>/<c>--exec-batch</c> commands, one per occurrence, each its program and arguments.</summary>
    public IReadOnlyList<IReadOnlyList<string>> ExecBatchCommands { get; init; } = [];

    /// <summary><c>--batch-size</c>: the most results per <c>--exec-batch</c> run; 0, fd's default, for no limit. The last value given wins.</summary>
    public ulong BatchSize { get; init; }

    /// <summary>
    /// <c>-j</c>/<c>--threads</c>: how many threads fd searches and runs commands with, at least 1; the last value
    /// given wins. <see langword="null"/> when not given, where fd uses the number of logical CPUs.
    /// </summary>
    public ulong? Threads { get; init; }

    /// <summary><c>-S</c>/<c>--size</c>: every size constraint, in the order given; an entry must meet them all.</summary>
    public IReadOnlyList<SizeConstraint> Sizes { get; init; } = [];

    /// <summary>
    /// <c>--changed-within</c> values and its aliases' (<c>--change-newer-than</c>, <c>--newer</c>,
    /// <c>--changed-after</c>), every occurrence in the order given; fd uses the last.
    /// </summary>
    public IReadOnlyList<string> ChangedWithin { get; init; } = [];

    /// <summary>
    /// <c>--changed-before</c> values and its aliases' (<c>--change-older-than</c>, <c>--older</c>),
    /// every occurrence in the order given; fd uses the last.
    /// </summary>
    public IReadOnlyList<string> ChangedBefore { get; init; } = [];

    /// <summary>
    /// <c>-o</c>/<c>--owner</c> (Unix only): the owner an entry must have; the last value given wins, though fd
    /// refuses an invalid earlier one. <see langword="null"/> when not given, or given <c>""</c> or <c>":"</c>, which check nothing.
    /// </summary>
    public OwnerFilter? Owner { get; init; }

    /// <summary><c>-c</c>/<c>--color</c>: when to colour the results; the last value given wins. <see cref="ColorChoice.Auto"/>, fd's default, when not given.</summary>
    public ColorChoice Color { get; init; } = ColorChoice.Auto;

    /// <summary><c>--format</c>: the template each result is printed through; the last value given wins. <see langword="null"/> when not given.</summary>
    public string? Format { get; init; }

    /// <summary><c>--path-separator</c>: the text printed for each path separator, unchecked; the last value given wins. <see langword="null"/> when not given.</summary>
    public string? PathSeparator { get; init; }

    /// <summary>
    /// <c>--strip-cwd-prefix</c>: whether results lose their leading <c>./</c> when no search path is given; the last one given
    /// wins, and without a value it is <see cref="FdWhen.Always"/>. With <see cref="FdWhen.Auto"/>, fd's default, they lose it
    /// unless <c>-0</c>, <c>-x</c> or <c>-X</c> is given.
    /// </summary>
    public FdWhen StripCwdPrefix { get; init; }

    /// <summary>
    /// <c>-h</c>, <c>--help</c>, <c>-V</c>/<c>--version</c>: what to print instead of searching. fd reads nothing after the
    /// first of them. <see langword="null"/> when none was given.
    /// </summary>
    public FdInformation? Information { get; init; }
}
