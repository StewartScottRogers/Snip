namespace Snip.Miller.Dsl.Functions;

/// <summary>A <see cref="IMillerRandomSource"/> that draws from a <see cref="Random"/>.</summary>
/// <param name="random">The generator to draw from; seed it for a repeatable sequence.</param>
public sealed class MillerRandomSource(Random random) : IMillerRandomSource
{
    private readonly Random random = random ?? throw new ArgumentNullException(nameof(random));

    /// <inheritdoc/>
    public double NextFloat64() => this.random.NextDouble();

    /// <inheritdoc/>
    public uint NextUInt32() => (uint)this.random.NextInt64(1L << 32);

    /// <inheritdoc/>
    public long NextInt63() => this.random.NextInt64();
}
