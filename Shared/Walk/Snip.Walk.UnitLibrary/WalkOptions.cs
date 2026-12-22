using Snip.Ignore;

namespace Snip.Walk;

/// <summary>What a walk visits, and in what order.</summary>
public sealed record WalkOptions
{
    /// <summary>Which ignore files and hidden entries to skip, or null to skip nothing. Search roots are never skipped.</summary>
    public IgnoreOptions? Ignore { get; init; } = new();

    /// <summary>Entries nearer their search root than this are walked through but not visited.</summary>
    public int MinimumDepth { get; init; }

    /// <summary>Entries further below their search root than this are not reached; null for no limit.</summary>
    public int? MaximumDepth { get; init; }

    /// <summary>Whether links are followed. A search root that is a link is followed either way.</summary>
    public bool FollowLinks { get; init; }

    /// <summary>
    /// Whether a link that cannot be followed is reported even when <see cref="Ignore"/> skips it, as fd does. ripgrep
    /// does not. A link loop is reported either way, as both do.
    /// </summary>
    public bool ReportIgnoredLinksNotFollowed { get; init; }

    /// <summary>Whether to stay out of directories on another file system than their search root's. They are still visited.</summary>
    public bool StayOnFileSystem { get; init; }

    /// <summary>
    /// When set, the walk uses one thread and goes depth first, visiting each directory's entries in this order of their
    /// names. When null, it is parallel and its order is not predictable.
    /// </summary>
    public IComparer<string>? NameOrder { get; init; }

    /// <summary>How many threads a parallel walk uses.</summary>
    public int ThreadCount { get; init; } = Environment.ProcessorCount;
}
