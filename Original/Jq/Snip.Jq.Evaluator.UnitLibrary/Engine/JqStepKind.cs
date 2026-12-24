namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// What one step of a <see cref="JqGenerator{T}"/> asks its <see cref="JqDriver{T}"/> to do.
/// </summary>
internal enum JqStepKind
{
    /// <summary>The generator has no more outputs: the driver drops it and resumes the one beneath.</summary>
    Done,

    /// <summary>The generator gives an output and may give more.</summary>
    Yield,

    /// <summary>The generator gives its last output: the driver drops it, so a parent knows nothing follows.</summary>
    YieldLast,

    /// <summary>The generator hands over to another until that one is done, then resumes.</summary>
    Push,

    /// <summary>The generator's remaining outputs are exactly another's: the driver puts that one in its place (jq's tail call).</summary>
    Tail,

    /// <summary>The generator needs the next result of a source, which has a driver of its own, before it goes on.</summary>
    Await,

    /// <summary>The generator raises a jq error.</summary>
    Raise,
}
