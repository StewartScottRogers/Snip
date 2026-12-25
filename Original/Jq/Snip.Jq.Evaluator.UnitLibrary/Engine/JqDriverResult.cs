namespace Snip.Jq.Evaluator.Engine;

/// <summary>What a run of a <see cref="JqDriver{T}"/> left for the generator that awaited it.</summary>
internal enum JqDriverResult
{
    /// <summary>Nothing: it was not run yet, or its result was taken.</summary>
    None,

    /// <summary>An output, more possibly to follow.</summary>
    Output,

    /// <summary>An output known to be the last.</summary>
    LastOutput,

    /// <summary>The end: there was no further output.</summary>
    End,
}
