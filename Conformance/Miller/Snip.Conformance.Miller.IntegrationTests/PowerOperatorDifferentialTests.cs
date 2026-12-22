using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace Snip.Conformance.Miller;

/// <summary>Compares every digit of <c>**</c>'s float results with the pinned mlr 6.24.0.</summary>
/// <remarks>
/// Whole exponents give the same bits in every build of mlr. Exponents with a fraction go through Go's <c>Exp</c>
/// and <c>Log</c>, which its arm64 build computes another way than its amd64 build; snip gives the amd64 answer on
/// every platform (ADR-0184), so those cases end Inconclusive on arm64.
/// </remarks>
[TestClass]
[TestCategory("Integration")]
public sealed class PowerOperatorDifferentialTests
{
    private const int SamplesPerKind = 4000;

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow("5**70")]
    [DataRow("7**80")]
    [DataRow("1.1**10")]
    [DataRow("0.1**7")]
    [DataRow("(-1.5)**3.0")]
    [DataRow("(-8.0)**0.5")]
    [DataRow("10.0**400.0")]
    [DataRow("(-(10.0**400.0))**(-3.0)")]
    [DataRow("0.0**(-1.0)")]
    public async Task WholeExponentOrSpecialCase_MatchesMlr(string expression) => await this.AssertPrintsAsMlrAsync(expression);

    [TestMethod]
    [DataRow("1.7**33.3")]
    [DataRow("2.0**0.75")]
    [DataRow("0.7071067811865476**0.3")]
    [DataRow("1e-310**0.3")]
    public async Task ExponentWithFraction_MatchesMlrOnAmd64(string expression)
    {
        RequireAmd64();

        await this.AssertPrintsAsMlrAsync(expression);
    }

    [TestMethod]
    public async Task RandomBasesAndWholeExponents_MatchesMlr()
    {
        Random random = new(468);
        StringBuilder input = new("x,y\n");
        for (int index = 0; index < SamplesPerKind; index++)
        {
            AppendPair(input, Math.Round((random.NextDouble() * 20) - 10, 3), random.Next(-300, 301));
            AppendPair(input, 1 + ((random.NextDouble() - 0.5) * 1e-6), random.NextInt64(-1L << 40, 1L << 40));
            input.Append(CultureInfo.InvariantCulture, $"{random.Next(-60, 61)},{random.Next(-80, 81)}\n");
            input.Append(CultureInfo.InvariantCulture, $"{random.NextInt64()},{random.Next(-20, 21)}\n");
        }

        await this.AssertSampleMatchesAsync(input.ToString());
    }

    [TestMethod]
    public async Task RandomBasesAndExponentsWithFractions_MatchesMlrOnAmd64()
    {
        RequireAmd64();
        Random random = new(469);
        StringBuilder input = new("x,y\n");
        for (int index = 0; index < SamplesPerKind; index++)
        {
            AppendPair(input, random.NextDouble() * 10, (random.NextDouble() * 20) - 10);
            AppendPair(input, AnyFloat(random), AnyFloat(random));
            AppendPair(input, BitConverter.UInt64BitsToDouble((ulong)random.NextInt64(1, 0x7FF0000000000000)), (random.NextDouble() * 6) - 3);
            AppendPair(input, BitConverter.UInt64BitsToDouble((ulong)random.NextInt64(1, 1L << 52)), (random.NextDouble() * 4) - 2);
            AppendPair(input, 1 + random.NextDouble(), -1000 - (random.NextDouble() * 1080));
        }

        await this.AssertSampleMatchesAsync(input.ToString());
    }

    private static void RequireAmd64()
    {
        if (RuntimeInformation.OSArchitecture != Architecture.X64)
        {
            Assert.Inconclusive("mlr's own answer for an exponent with a fraction differs between its amd64 and arm64 builds (ADR-0184).");
        }
    }

    private static double AnyFloat(Random random)
    {
        double value;
        do
        {
            value = BitConverter.Int64BitsToDouble(random.NextInt64(long.MinValue, long.MaxValue));
        }
        while (!double.IsFinite(value));
        return value;
    }

    // The exponent form keeps a whole number a float when Miller reads it.
    private static void AppendPair(StringBuilder input, double x, double y) =>
        input.Append(CultureInfo.InvariantCulture, $"{x:E16},{y:E16}\n");

    private async Task AssertPrintsAsMlrAsync(string expression) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesAsync(TestContext, "-n", "put", $"end{{print {expression}}}")).ExitCode);

    private async Task AssertSampleMatchesAsync(string input) =>
        Assert.AreEqual(0, (await MillerComparer.AssertMatchesWithInputAsync(TestContext, input, "--icsv", "--ojsonl", "put", "$z = $x ** $y")).ExitCode);
}
