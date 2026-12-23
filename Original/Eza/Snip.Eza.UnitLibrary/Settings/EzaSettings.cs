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

    /// <summary>Gets whether a symbolic link is shown by its target (<c>-X</c>/<c>--dereference</c>).</summary>
    public bool Dereference { get; init; }

    /// <summary>Gets whether a directory's size is the total of everything in it (<c>--total-size</c>).</summary>
    public bool TotalSize { get; init; }

    /// <summary>Gets whether the file system mounted on an entry is printed after its name (<c>-M</c>/<c>--mounts</c>, in a view that has it).</summary>
    public bool ShowsMounts { get; init; }

    /// <summary>Gets whether extended attributes are listed below their entry (<c>-@</c>/<c>--extended</c>, in a view that has them).</summary>
    public bool ShowsExtendedAttributes { get; init; }

    /// <summary>Gets whether extended attributes are read: to be listed, or for the <c>@</c> the long view's permissions end in.</summary>
    public bool ReadsExtendedAttributes { get; init; }

    /// <summary>Gets the separator of file names read from standard input (<c>EZA_STDIN_SEPARATOR</c>, a line feed by default).</summary>
    public string StdinSeparator { get; init; } = "\n";
}
