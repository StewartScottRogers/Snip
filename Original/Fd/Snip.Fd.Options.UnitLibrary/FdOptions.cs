using Snip.Fd.Filters;
using Snip.Output;

namespace Snip.Fd.Options;

/// <summary>An fd command line of the first slice, parsed: what fd 10.5.2 would search for and how.</summary>
public sealed record FdOptions
{
    /// <summary>The pattern, the first positional argument; <see langword="null"/> when none was given.</summary>
    public string? Pattern { get; init; }

    /// <summary>The search paths, every positional argument after the pattern, in order.</summary>
    public IReadOnlyList<string> SearchPaths { get; init; } = [];

    /// <summary><c>-e</c>/<c>--extension</c> values, in the order given.</summary>
    public IReadOnlyList<string> Extensions { get; init; } = [];

    /// <summary><c>-t</c>/<c>--type</c> values, in the order given.</summary>
    public IReadOnlyList<FdFileType> FileTypes { get; init; } = [];

    /// <summary><c>-H</c>/<c>--hidden</c>: hidden entries are searched too.</summary>
    public bool Hidden { get; init; }

    /// <summary><c>-I</c>/<c>--no-ignore</c>: entries ignore files name are searched too.</summary>
    public bool NoIgnore { get; init; }

    /// <summary><c>-d</c>/<c>--max-depth</c>: the deepest level to descend; the last value given wins.</summary>
    public ulong? MaxDepth { get; init; }

    /// <summary>
    /// <c>-L</c>/<c>--follow</c> and its alias <c>--dereference</c>: links are followed; <c>--no-follow</c> undoes it,
    /// and the last of them given wins.
    /// </summary>
    public bool Follow { get; init; }

    /// <summary><c>--show-errors</c>: paths the search could not read are reported.</summary>
    public bool ShowErrors { get; init; }

    /// <summary><c>--one-file-system</c> and its aliases <c>--mount</c> and <c>--xdev</c>: directories on another file system than their search path's are not entered.</summary>
    public bool OneFileSystem { get; init; }

    /// <summary><c>-a</c>/<c>--absolute-path</c>: results are printed as absolute paths.</summary>
    public bool AbsolutePath { get; init; }

    /// <summary><c>-0</c>/<c>--print0</c>: each result ends in NUL instead of a newline.</summary>
    public bool NullSeparator { get; init; }

    /// <summary><c>-g</c>/<c>--glob</c>: the pattern is a glob, not a regular expression.</summary>
    public bool Glob { get; init; }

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

    /// <summary>
    /// <c>-h</c>, <c>--help</c>, <c>-V</c>/<c>--version</c>: what to print instead of searching. fd reads nothing after the
    /// first of them. <see langword="null"/> when none was given.
    /// </summary>
    public FdInformation? Information { get; init; }
}
