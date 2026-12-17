namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The random numbers Miller's <c>urand</c>, <c>urand32</c>, <c>urandint</c>, <c>urandrange</c> and
/// <c>urandelement</c> draw, as the three draws Miller's <c>pkg/lib/rand.go</c> makes of Go's generator.
/// </summary>
public interface IMillerRandomSource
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
