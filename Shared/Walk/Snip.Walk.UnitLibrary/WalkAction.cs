namespace Snip.Walk;

/// <summary>What a walk does after it has shown a visitor an entry.</summary>
public enum WalkAction
{
    /// <summary>Go on, and into the entry when it is a directory.</summary>
    Continue,

    /// <summary>Go on, but not into the entry.</summary>
    SkipContents,

    /// <summary>Stop the whole walk. Other threads may still finish the entry they are visiting.</summary>
    Stop,
}
