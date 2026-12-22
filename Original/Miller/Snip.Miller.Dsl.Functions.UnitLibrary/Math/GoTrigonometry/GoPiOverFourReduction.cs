using System.Numerics;

namespace Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

/// <summary>
/// Go's reduction of an angle to an octant (a multiple of Pi/4) and what is left of it, ported from go1.24.0's
/// <c>src/math/sin.go</c> (the three-part Pi/4 below 2**29) and <c>src/math/trig_reduce.go</c> (Payne-Hanek from
/// 2**29 up). BSD-3-Clause, Copyright The Go Authors; <c>sin.go</c> credits the Cephes Math Library, Copyright 1984,
/// 1987, 1989, 1992 by Stephen L. Moshier, which "may be used freely".
/// </summary>
internal static class GoPiOverFourReduction
{
    private const double PayneHanekThreshold = 1 << 29;
    private const double FourOverPi = 1.27323954473516268615107010698140931;
    private const double PiOverFour = Math.PI / 4;

    // Pi/4 split into three parts.
    private const double PiOverFourHigh = 7.85398125648498535156e-1;
    private const double PiOverFourMiddle = 3.77489470793079817668e-8;
    private const double PiOverFourLow = 2.69515142907905952645e-15;

    private const int MantissaBits = 52;
    private const int ExponentBias = 1023;

    // The binary digits of 4/Pi: the sum of word[i] * 2**(-64 * i).
    private static readonly ulong[] FourOverPiWords =
    [
        0x0000000000000001, 0x45f306dc9c882a53, 0xf84eafa3ea69bb81, 0xb6c52b3278872083,
        0xfca2c757bd778ac3, 0x6e48dc74849ba5c0, 0x0c925dd413a32439, 0xfc3bd63962534e7d,
        0xd1046bea5d768909, 0xd338e04d68befc82, 0x7323ac7306a673e9, 0x3908bf177bf25076,
        0x3ff12fffbc0b301f, 0xde5e2316b414da3e, 0xda6cfd9e4f96136e, 0x9e8c7ecd3cbfd45a,
        0xea4f758fd7cbe2f6, 0x7a0e73ef14a525d4, 0xd7f6bf623f1aba10, 0xac06608df8f6d757,
    ];

    /// <summary>Reduces an angle to an even octant and the angle left over, between -Pi/4 and Pi/4.</summary>
    /// <param name="x">The angle in radians: finite and not negative.</param>
    /// <returns>The octant modulo 8 (0, 2, 4 or 6) and the angle left over.</returns>
    public static (int Octant, double Remainder) Reduce(double x)
    {
        if (x >= PayneHanekThreshold)
        {
            return ReduceHuge(x);
        }

        int octant = (int)(x * FourOverPi);
        octant += octant & 1;
        double y = octant;
        return (octant & 7, x - (y * PiOverFourHigh) - (y * PiOverFourMiddle) - (y * PiOverFourLow));
    }

    /// <summary>Go's <c>trigReduce</c>: the mantissa times the 192 bits of 4/Pi that matter for its exponent.</summary>
    private static (int Octant, double Remainder) ReduceHuge(double x)
    {
        ulong bits = BitConverter.DoubleToUInt64Bits(x);
        int exponent = (int)(bits >> MantissaBits) - ExponentBias - MantissaBits;
        ulong mantissa = (bits & ((1UL << MantissaBits) - 1)) | (1UL << MantissaBits);

        int firstBit = exponent + 61;
        ulong productHigh = FourOverPiBits(firstBit) * mantissa;
        ulong middleHigh = Math.BigMul(FourOverPiBits(firstBit + 64), mantissa, out ulong middleLow);
        ulong lowHigh = Math.BigMul(FourOverPiBits(firstBit + 128), mantissa, out _);
        UInt128 product = new UInt128(productHigh, 0) + new UInt128(middleHigh, middleLow) + lowHigh;

        // The top three bits are the octant; the rest is the fraction of an octant.
        int octant = (int)(product >> 125);
        double fraction = FractionToDouble((ulong)(product >> 61), (ulong)product);
        if ((octant & 1) == 1)
        {
            octant = (octant + 1) & 7;
            fraction--;
        }

        return (octant, fraction * PiOverFour);
    }

    /// <summary>The 64 bits of 4/Pi's digits that start at <paramref name="firstBit"/>.</summary>
    private static ulong FourOverPiBits(int firstBit)
    {
        int word = firstBit / 64;
        return (ulong)(new UInt128(FourOverPiWords[word], FourOverPiWords[word + 1]) >> (64 - (firstBit % 64)));
    }

    /// <summary>
    /// The fraction of an octant as a double, cut off after 53 bits. As in Go, the bits that fill the mantissa when
    /// <paramref name="fraction"/> starts with zeros are the first of <paramref name="lowProduct"/>, although its first
    /// three are already the last three of <paramref name="fraction"/>: the last digits depend on it.
    /// </summary>
    /// <param name="fraction">The fraction's first 64 bits; the first is worth a half.</param>
    /// <param name="lowProduct">The product's low 64 bits.</param>
    private static double FractionToDouble(ulong fraction, ulong lowProduct)
    {
        int shift = BitOperations.LeadingZeroCount(fraction) + 1;
        ulong mantissa = ((fraction << shift) | (lowProduct >> (64 - shift))) >> (64 - MantissaBits);
        return BitConverter.UInt64BitsToDouble(((ulong)(ExponentBias - shift) << MantissaBits) | mantissa);
    }
}
