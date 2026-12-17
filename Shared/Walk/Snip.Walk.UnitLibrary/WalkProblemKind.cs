namespace Snip.Walk;

/// <summary>What went wrong at one path of a walk.</summary>
public enum WalkProblemKind
{
    /// <summary>The path is missing, or it is a directory that cannot be identified or listed.</summary>
    Unreadable,

    /// <summary>The path is a link that could not be followed, such as one whose target is gone.</summary>
    LinkNotFollowed,

    /// <summary>The path is a link to a directory it is itself inside of.</summary>
    LinkLoop,
}
