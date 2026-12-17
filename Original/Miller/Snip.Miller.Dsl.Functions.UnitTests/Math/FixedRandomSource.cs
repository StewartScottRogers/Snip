namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>A random source that gives the same draws every time.</summary>
/// <param name="float64">What <see cref="NextFloat64"/> gives.</param>
/// <param name="uint32">What <see cref="NextUInt32"/> gives.</param>
/// <param name="int63">What <see cref="NextInt63"/> gives.</param>
internal sealed class FixedRandomSource(double float64, uint uint32 = 0, long int63 = 0) : IMillerRandomSource
{
    /// <inheritdoc/>
    public double NextFloat64() => float64;

    /// <inheritdoc/>
    public uint NextUInt32() => uint32;

    /// <inheritdoc/>
    public long NextInt63() => int63;
}
