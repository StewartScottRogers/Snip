using Snip.Miller.Dsl.Functions.MathFunctions;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// Miller's random numbers, the ones <c>mlr --seed</c> gives for the same seed: <c>pkg/lib/rand.go</c> of Miller v6.24.0 (BSD-2-Clause)
/// over the <c>Float64</c>, <c>Uint32</c> and <c>Int63</c> of go1.26.10's <c>src/math/rand/rand.go</c> (BSD-3-Clause,
/// Copyright 2009 The Go Authors). All three draw from one generator, so each draw moves the others on.
/// </summary>
public sealed class MillerRandomSource : IMillerRandomSource
{
    private const double TwoToThe63 = 9223372036854775808.0;

    private readonly GoRandomGenerator generator;

    /// <summary>Makes a source that gives the numbers <c>mlr --seed</c> gives for <paramref name="seed"/>.</summary>
    /// <param name="seed">The seed.</param>
    public MillerRandomSource(long seed)
        : this(new GoRandomGenerator(seed))
    {
    }

    /// <summary>Makes a source that draws from <paramref name="generator"/>.</summary>
    /// <param name="generator">The generator.</param>
    internal MillerRandomSource(GoRandomGenerator generator) => this.generator = generator;

    /// <inheritdoc/>
    public double NextFloat64()
    {
        double drawn;
        do
        {
            // A draw just below 2**63 rounds up to 1, which is out of range: Go draws again.
            drawn = this.generator.NextInt63() / TwoToThe63;
        }
        while (drawn == 1);

        return drawn;
    }

    /// <inheritdoc/>
    public uint NextUInt32() => (uint)(this.generator.NextInt63() >> 31);

    /// <inheritdoc/>
    public long NextInt63() => this.generator.NextInt63();
}
