namespace Snip.Ripgrep.Selecting;

/// <summary>What the <c>-g</c> and <c>--iglob</c> globs say about one path.</summary>
internal enum OverrideVerdict
{
    /// <summary>Nothing: the ignore files, the file types and hiddenness decide.</summary>
    NoOpinion,

    /// <summary>Search it, whatever the ignore files say and even when it is hidden.</summary>
    Selected,

    /// <summary>Skip it.</summary>
    Rejected,
}
