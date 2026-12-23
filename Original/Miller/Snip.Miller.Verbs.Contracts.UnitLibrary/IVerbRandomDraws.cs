namespace Snip.Miller.Verbs.Contracts;

/// <summary>
/// The run's random numbers, as the draws Miller's <c>pkg/lib/rand.go</c> makes of Go's generator. The DSL's
/// <c>urand</c> family draws from the same sequence, so a verb must make the draws mlr makes, in mlr's order.
/// </summary>
public interface IVerbRandomDraws
{
    /// <summary>Draws a float uniformly distributed on [0, 1), as Go's <c>Float64</c>.</summary>
    /// <returns>The float.</returns>
    double NextFloat64();

    /// <summary>Draws an int uniformly distributed on [0, 2**32), as Go's <c>Uint32</c>.</summary>
    /// <returns>The int.</returns>
    uint NextUInt32();

    /// <summary>Draws a non-negative int uniformly distributed below 2**63, as Go's <c>Int63</c>.</summary>
    /// <returns>The int.</returns>
    long NextInt63();
}
