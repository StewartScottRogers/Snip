namespace Snip.Fd.Filters;

/// <summary>Which side of its reference time a <see cref="TimeConstraint"/> keeps.</summary>
public enum TimeConstraintKind
{
    /// <summary><c>--changed-within</c>: modified after the reference time.</summary>
    ChangedWithin,

    /// <summary><c>--changed-before</c>: modified before the reference time.</summary>
    ChangedBefore,
}
