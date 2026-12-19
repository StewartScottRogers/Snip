namespace Snip.Fzf.Session.Matching;

/// <summary>
/// Which list of items a match ran over, as fzf 0.76.0's <c>revision</c> (<c>src/core.go</c>): the major number moves
/// on <c>reload</c>, when item indices start again; the minor number moves when the same items change in place
/// (<c>--tail</c> dropping records, <c>change-nth</c>, <c>exclude</c>).
/// </summary>
/// <param name="Major">The reload count.</param>
/// <param name="Minor">The in-place change count since the last reload.</param>
public readonly record struct FzfRevision(int Major, int Minor)
{
    /// <summary>Tells whether item indices of both revisions name the same items: they share the major number.</summary>
    /// <param name="other">The other revision.</param>
    /// <returns><see langword="true"/> when the major numbers are equal.</returns>
    public bool IsCompatibleWith(FzfRevision other) => Major == other.Major;

    /// <summary>The revision after a reload: the next major number, minor 0.</summary>
    /// <returns>The next major revision.</returns>
    public FzfRevision NextMajor() => new(Major + 1, 0);

    /// <summary>The revision after the items changed in place: the next minor number.</summary>
    /// <returns>The next minor revision.</returns>
    public FzfRevision NextMinor() => this with { Minor = Minor + 1 };
}
