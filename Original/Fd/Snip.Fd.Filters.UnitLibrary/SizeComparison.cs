namespace Snip.Fd.Filters;

/// <summary>How a <see cref="SizeConstraint"/> compares a file's length with its limit.</summary>
public enum SizeComparison
{
    /// <summary>No sign: exactly the limit.</summary>
    Exactly,

    /// <summary><c>+</c>: at least the limit.</summary>
    AtLeast,

    /// <summary><c>-</c>: at most the limit.</summary>
    AtMost,
}
