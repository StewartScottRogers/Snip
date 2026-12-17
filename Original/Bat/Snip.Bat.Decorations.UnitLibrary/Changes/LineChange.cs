namespace Snip.Bat.Decorations.Changes;

/// <summary>
/// How Git changed one line of the working file, as bat 0.27.0's <c>src/diff.rs</c> records it.
/// </summary>
public enum LineChange
{
    /// <summary>The line was added (marker <c>+</c>, green).</summary>
    Added,

    /// <summary>Lines were removed above the first line (marker <c>‾</c>, red).</summary>
    RemovedAbove,

    /// <summary>Lines were removed below this line (marker <c>_</c>, red).</summary>
    RemovedBelow,

    /// <summary>The line was changed (marker <c>~</c>, yellow).</summary>
    Modified,
}
