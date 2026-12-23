namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// The generator behind Go's <c>math/rand</c> <c>NewSource</c>, ported from go1.26.10's
/// <c>src/math/rand/rng.go</c> (BSD-3-Clause, Copyright 2009 The Go Authors): the additive lagged Fibonacci
/// generator of DP Mitchell and JA Reeds. The same seed gives the same numbers as Go.
/// </summary>
internal sealed class GoRandomGenerator
{
    /// <summary>The number of places in the register.</summary>
    internal const int RegisterLength = 607;

    private const int TapDistance = 273;
    private const int LehmerModulus = int.MaxValue;
    private const int SeedInPlaceOfZero = 89482311;
    private const int DiscardedSeedSteps = 20;

    private readonly long[] register;
    private int tap;
    private int feed = RegisterLength - TapDistance;

    /// <summary>Makes a generator whose register is filled from <paramref name="seed"/>, as Go's <c>Seed</c> does.</summary>
    /// <param name="seed">The seed; seeds equal modulo 2**31 - 1 give the same numbers.</param>
    public GoRandomGenerator(long seed)
        : this(RegisterFrom(seed))
    {
    }

    /// <summary>Makes a generator over a register that is already filled.</summary>
    /// <param name="register">The <see cref="RegisterLength"/> values of the register, which the generator changes.</param>
    internal GoRandomGenerator(long[] register) => this.register = register;

    /// <summary>Draws a non-negative int uniformly distributed below 2**63, as Go's <c>Int63</c>.</summary>
    /// <returns>The int.</returns>
    public long NextInt63()
    {
        this.tap = PlaceBefore(this.tap);
        this.feed = PlaceBefore(this.feed);
        long sum = unchecked(this.register[this.feed] + this.register[this.tap]);
        this.register[this.feed] = sum;
        return sum & long.MaxValue;
    }

    private static int PlaceBefore(int place) => place == 0 ? RegisterLength - 1 : place - 1;

    private static long[] RegisterFrom(long seed)
    {
        long state = StartingState(seed);
        for (int step = 0; step < DiscardedSeedSteps; step++)
        {
            state = NextSeedState(state);
        }

        long[] register = new long[RegisterLength];
        for (int place = 0; place < RegisterLength; place++)
        {
            long high = NextSeedState(state);
            long middle = NextSeedState(high);
            state = NextSeedState(middle);
            register[place] = (high << 40) ^ (middle << 20) ^ state ^ GoRandomSeedTable.Values[place];
        }

        return register;
    }

    private static long StartingState(long seed)
    {
        long state = seed % LehmerModulus;
        if (state < 0)
        {
            state += LehmerModulus;
        }

        return state == 0 ? SeedInPlaceOfZero : state;
    }

    /// <summary>Go's <c>seedrand</c>: 48271 * <paramref name="state"/> modulo 2**31 - 1.</summary>
    private static long NextSeedState(long state) => 48271 * state % LehmerModulus;
}
