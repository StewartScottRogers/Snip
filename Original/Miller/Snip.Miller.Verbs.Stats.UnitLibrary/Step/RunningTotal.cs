namespace Snip.Miller.Verbs.Stats.Step;

/// <summary>The running totals <see cref="RunningStepper"/> keeps.</summary>
internal enum RunningTotal
{
    /// <summary><c>rsum</c>.</summary>
    Sum,

    /// <summary><c>rprod</c>.</summary>
    Product,

    /// <summary><c>counter</c>.</summary>
    Counter,
}
