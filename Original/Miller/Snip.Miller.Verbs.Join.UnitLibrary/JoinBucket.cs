using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>The left records that share one set of join-field values, and whether any right record paired with them.</summary>
/// <param name="leftFieldValues">The shared join-field values, or <see langword="null"/> for the sorted join's empty bucket.</param>
internal sealed class JoinBucket(IReadOnlyList<MillerValue>? leftFieldValues)
{
    /// <summary>Gets the shared join-field values, or <see langword="null"/> for the sorted join's empty bucket.</summary>
    internal IReadOnlyList<MillerValue>? LeftFieldValues { get; } = leftFieldValues;

    /// <summary>Gets the left records, in file order.</summary>
    internal List<LeftRecord> Records { get; } = [];

    /// <summary>Gets or sets a value indicating whether a right record paired with the bucket.</summary>
    internal bool WasPaired { get; set; }
}
