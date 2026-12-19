namespace Snip.Miller.Verbs.Stats.MergeFields;

/// <summary>How merge-fields chooses the fields it merges.</summary>
internal enum MergeMode
{
    /// <summary>No <c>-f</c>, <c>-r</c> or <c>-c</c> given.</summary>
    Unspecified,

    /// <summary><c>-f</c>: fields by name.</summary>
    ByNameList,

    /// <summary><c>-r</c>: fields whose names match a regex.</summary>
    ByNameRegex,

    /// <summary><c>-c</c>: fields whose names match, merged by the name left after removing the match.</summary>
    ByCollapsing,
}
