using Snip.Eza.Code;
using Snip.Eza.Render;
using Snip.Eza.Sorting;

namespace Snip.Eza.Settings;

/// <summary>Everything one <c>snip list</c> run does, read from eza's options and environment.</summary>
/// <param name="Render">How entries are printed.</param>
/// <param name="Filter">Which entries are listed.</param>
/// <param name="Sort">The order they are listed in.</param>
internal sealed record EzaSettings(RenderSettings Render, EzaFilterOptions Filter, EzaSortOptions Sort)
{
    /// <summary>Gets what the <c>--code</c> table shows, or <see langword="null"/> to list entries; it wins over every view.</summary>
    public CodeMode? CodeTable { get; init; }

    /// <summary>Gets what the <c>--loc</c> columns show, or <see langword="null"/> for none; only the long view has them.</summary>
    public CodeMode? CodeColumns { get; init; }

    /// <summary>Gets whether the git repository column shows each repository's state: <see langword="false"/> under <c>--git-repos-no-status</c> alone.</summary>
    public bool GitRepositoryStates { get; init; }

    /// <summary>Gets whether <c>-T</c>/<c>--tree</c> was given; it wins over <c>-R</c>.</summary>
    public bool Tree { get; init; }

    /// <summary>Gets whether <c>-R</c>/<c>--recurse</c> was given.</summary>
    public bool Recurse { get; init; }

    /// <summary>Gets the <c>-L</c>/<c>--level</c> depth limit of a tree or recursion, or <see langword="null"/>.</summary>
    public int? Level { get; init; }

    /// <summary>Gets whether <c>--follow-symlinks</c> was given.</summary>
    public bool FollowSymlinks { get; init; }

    /// <summary>Gets the separator of file names read from standard input (<c>EZA_STDIN_SEPARATOR</c>, a line feed by default).</summary>
    public string StdinSeparator { get; init; } = "\n";
}
