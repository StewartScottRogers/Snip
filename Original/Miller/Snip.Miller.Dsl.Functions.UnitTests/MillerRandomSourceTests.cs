using Snip.Miller.Dsl.Functions.MathFunctions;

namespace Snip.Miller.Dsl.Functions;

/// <summary>
/// The numbers a seed gives. Every expected value was measured with mlr 6.24.0:
/// <c>mlr -n --seed ... put 'end{print urand(); print urand32(); ...}'</c>.
/// </summary>
[TestClass]
public sealed class MillerRandomSourceTests
{
    [TestMethod]
    [DataRow(1L, 0.6046602879796196, 4039455774U, 214391941632541L, 0.8131388677093145)]
    [DataRow(0L, 0.9451961492941164, 1052117029U, 215042823913192L, 0.15854130143507755)]
    [DataRow(-5L, 0.1964231528691937, 2061878183U, 214703066230151L, 0.47633222323915936)]
    [DataRow(-1L, 0.3951876009960174, 256193504U, 215019586279323L, 0.8912607873820102)]
    [DataRow(long.MaxValue, 0.6046602879796196, 4039455774U, 214391941632541L, 0.8131388677093145)]
    [DataRow(long.MinValue, 0.8328240056498365, 3155860137U, 214470486522546L, 0.03989453394329858)]
    public void Draws_Seed_GiveMlrsNumbersOverALongRun(long seed, double first, uint second, long sumOfALongRun, double last)
    {
        MillerRandomSource source = new(seed);

        Assert.AreEqual(first, source.NextFloat64());
        Assert.AreEqual(second, source.NextUInt32());

        // The measured program calls urandint, urandrange and urandelement here: one draw each.
        for (int draw = 0; draw < 3; draw++)
        {
            _ = source.NextInt63();
        }

        long sum = 0;
        for (int draw = 0; draw < 100_000; draw++)
        {
            sum += source.NextUInt32();
        }

        Assert.AreEqual(sumOfALongRun, sum);
        Assert.AreEqual(last, source.NextFloat64());
    }

    [TestMethod]
    [DataRow(int.MaxValue)]
    [DataRow(-int.MaxValue)]
    [DataRow(89482311L)]
    public void Draws_SeedThatIsZeroToGo_GiveSeedZerosNumbers(long seed)
    {
        MillerRandomSource source = new(seed);

        Assert.AreEqual(0.9451961492941164, source.NextFloat64());
        Assert.AreEqual(1052117029U, source.NextUInt32());
    }

    [TestMethod]
    public void NextFloat64_DrawThatRoundsUpToOne_DrawsAgain()
    {
        // From a register of zeros, the first draw adds places 333 and 606, and the second adds 332 and 605.
        long[] register = new long[GoRandomGenerator.RegisterLength];
        register[333] = long.MaxValue;
        register[332] = 1L << 62;
        MillerRandomSource source = new(new GoRandomGenerator(register));

        Assert.AreEqual(0.5, source.NextFloat64());
    }
}
