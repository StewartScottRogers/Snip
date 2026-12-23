using Snip.Miller.Dsl.Functions.MathFunctions.GoTrigonometry;

namespace Snip.Miller.Dsl.Functions.MathFunctions;

/// <summary>
/// Go's <c>math.Erf</c> and <c>math.Erfc</c>, ported from go1.24.0's <c>src/math/erf.go</c> (BSD-3-Clause,
/// from FreeBSD's <c>s_erf.c</c>, Copyright (C) 1993 by Sun Microsystems, Inc.; permission to use, copy,
/// modify and distribute this software is freely granted, provided that this notice is preserved), so
/// Miller's <c>erf</c>, <c>erfc</c>, <c>qnorm</c> and <c>invqnorm</c> give its exact bits.
/// The tails call <see cref="GoExp"/>, the Exp of mlr's amd64 build. The BCL has no erf.
/// </summary>
internal static class GoErrorFunctions
{
    private const double Erx = 8.45062911510467529297e-01;
    private const double Efx = 1.28379167095512586316e-01;
    private const double Efx8 = 1.02703333676410069053e+00;
    private const double Pp0 = 1.28379167095512558561e-01;
    private const double Pp1 = -3.25042107247001499370e-01;
    private const double Pp2 = -2.84817495755985104766e-02;
    private const double Pp3 = -5.77027029648944159157e-03;
    private const double Pp4 = -2.37630166566501626084e-05;
    private const double Qq1 = 3.97917223959155352819e-01;
    private const double Qq2 = 6.50222499887672944485e-02;
    private const double Qq3 = 5.08130628187576562776e-03;
    private const double Qq4 = 1.32494738004321644526e-04;
    private const double Qq5 = -3.96022827877536812320e-06;
    private const double Pa0 = -2.36211856075265944077e-03;
    private const double Pa1 = 4.14856118683748331666e-01;
    private const double Pa2 = -3.72207876035701323847e-01;
    private const double Pa3 = 3.18346619901161753674e-01;
    private const double Pa4 = -1.10894694282396677476e-01;
    private const double Pa5 = 3.54783043256182359371e-02;
    private const double Pa6 = -2.16637559486879084300e-03;
    private const double Qa1 = 1.06420880400844228286e-01;
    private const double Qa2 = 5.40397917702171048937e-01;
    private const double Qa3 = 7.18286544141962662868e-02;
    private const double Qa4 = 1.26171219808761642112e-01;
    private const double Qa5 = 1.36370839120290507362e-02;
    private const double Qa6 = 1.19844998467991074170e-02;
    private const double Ra0 = -9.86494403484714822705e-03;
    private const double Ra1 = -6.93858572707181764372e-01;
    private const double Ra2 = -1.05586262253232909814e+01;
    private const double Ra3 = -6.23753324503260060396e+01;
    private const double Ra4 = -1.62396669462573470355e+02;
    private const double Ra5 = -1.84605092906711035994e+02;
    private const double Ra6 = -8.12874355063065934246e+01;
    private const double Ra7 = -9.81432934416914548592e+00;
    private const double Sa1 = 1.96512716674392571292e+01;
    private const double Sa2 = 1.37657754143519042600e+02;
    private const double Sa3 = 4.34565877475229228821e+02;
    private const double Sa4 = 6.45387271733267880336e+02;
    private const double Sa5 = 4.29008140027567833386e+02;
    private const double Sa6 = 1.08635005541779435134e+02;
    private const double Sa7 = 6.57024977031928170135e+00;
    private const double Sa8 = -6.04244152148580987438e-02;
    private const double Rb0 = -9.86494292470009928597e-03;
    private const double Rb1 = -7.99283237680523006574e-01;
    private const double Rb2 = -1.77579549177547519889e+01;
    private const double Rb3 = -1.60636384855821916062e+02;
    private const double Rb4 = -6.37566443368389627722e+02;
    private const double Rb5 = -1.02509513161107724954e+03;
    private const double Rb6 = -4.83519191608651397019e+02;
    private const double Sb1 = 3.03380607434824582924e+01;
    private const double Sb2 = 3.25792512996573918826e+02;
    private const double Sb3 = 1.53672958608443695994e+03;
    private const double Sb4 = 3.19985821950859553908e+03;
    private const double Sb5 = 2.55305040643316442583e+03;
    private const double Sb6 = 4.74528541206955367215e+02;
    private const double Sb7 = -2.24409524465858183362e+01;
    private const double VeryTiny = 2.848094538889218e-306;
    private const double Small = 1.0 / (1 << 28);
    private const double Tiny = 1.0 / (1L << 56);

    /// <summary>Go's <c>math.Erf</c>: the error function.</summary>
    /// <param name="x">The argument.</param>
    /// <returns>erf(x); NaN and either zero are their own answer.</returns>
    public static double Erf(double x)
    {
        if (double.IsNaN(x) || x == 0)
        {
            return x;
        }

        double result = ErfOfMagnitude(Math.Abs(x));
        return x < 0 ? -result : result;
    }

    /// <summary>Go's <c>math.Erfc</c>: the complementary error function, 1 - erf(x).</summary>
    /// <param name="x">The argument.</param>
    /// <returns>erfc(x).</returns>
    public static double Erfc(double x)
    {
        if (double.IsNaN(x))
        {
            return x;
        }

        bool negative = x < 0;
        double magnitude = Math.Abs(x);
        return magnitude switch
        {
            < 0.84375 => ErfcNearZero(magnitude, negative),
            < 1.25 => ErfcNearOne(magnitude, negative),
            _ => ErfcTail(magnitude, negative),
        };
    }

    private static double ErfOfMagnitude(double magnitude) => magnitude switch
    {
        < 0.84375 => ErfNearZero(magnitude),
        < 1.25 => Erx + ErfNearOne(magnitude),
        >= 6 => 1,
        _ => 1 - (TailOverX(magnitude) / magnitude),
    };

    private static double ErfcNearZero(double magnitude, bool negative)
    {
        double temp = ErfcNearZeroPart(magnitude);
        return negative ? 1 + temp : 1 - temp;
    }

    private static double ErfcNearOne(double magnitude, bool negative)
    {
        double part = ErfNearOne(magnitude);
        return negative ? 1 + Erx + part : 1 - Erx - part;
    }

    private static double ErfNearZero(double x)
    {
        if (x < Small)
        {
            return x < VeryTiny ? 0.125 * ((8.0 * x) + (Efx8 * x)) : x + (Efx * x);
        }

        return x + (x * NearZeroRatio(x));
    }

    private static double ErfcNearZeroPart(double x)
    {
        if (x < Tiny)
        {
            return x;
        }

        double y = NearZeroRatio(x);
        return x < 0.25 ? x + (x * y) : 0.5 + ((x * y) + (x - 0.5));
    }

    private static double NearZeroRatio(double x)
    {
        double z = x * x;
        double r = Pp0 + (z * (Pp1 + (z * (Pp2 + (z * (Pp3 + (z * Pp4)))))));
        double s = 1 + (z * (Qq1 + (z * (Qq2 + (z * (Qq3 + (z * (Qq4 + (z * Qq5)))))))));
        return r / s;
    }

    private static double ErfNearOne(double x)
    {
        double s = x - 1;
        double p = Pa0 + (s * (Pa1 + (s * (Pa2 + (s * (Pa3 + (s * (Pa4 + (s * (Pa5 + (s * Pa6)))))))))));
        double q = 1 + (s * (Qa1 + (s * (Qa2 + (s * (Qa3 + (s * (Qa4 + (s * (Qa5 + (s * Qa6)))))))))));
        return p / q;
    }

    private static double ErfcTail(double x, bool negative)
    {
        if (x >= 28 || (negative && x > 6))
        {
            return negative ? 2 : 0;
        }

        double r = TailOverX(x) / x;
        return negative ? 2 - r : r;
    }

    /// <summary>The tail <c>r</c> of Go's erf and erfc for 1.25 &lt;= x &lt; 28, before it is divided by x.</summary>
    private static double TailOverX(double x)
    {
        double s = 1 / (x * x);
        double ratio = x < 1 / 0.35 ? TailRatioBelowOneOverPoint35(s) : TailRatioAboveOneOverPoint35(s);
        double z = BitConverter.UInt64BitsToDouble(BitConverter.DoubleToUInt64Bits(x) & 0xffffffff00000000);
        return GoExp.Exp((-z * z) - 0.5625) * GoExp.Exp(((z - x) * (z + x)) + ratio);
    }

    private static double TailRatioBelowOneOverPoint35(double s)
    {
        double r = Ra0 + (s * (Ra1 + (s * (Ra2 + (s * (Ra3 + (s * (Ra4 + (s * (Ra5 + (s * (Ra6 + (s * Ra7)))))))))))));
        double q = 1 + (s * (Sa1 + (s * (Sa2 + (s * (Sa3 + (s * (Sa4 + (s * (Sa5 + (s * (Sa6 + (s * (Sa7 + (s * Sa8)))))))))))))));
        return r / q;
    }

    private static double TailRatioAboveOneOverPoint35(double s)
    {
        double r = Rb0 + (s * (Rb1 + (s * (Rb2 + (s * (Rb3 + (s * (Rb4 + (s * (Rb5 + (s * Rb6)))))))))));
        double q = 1 + (s * (Sb1 + (s * (Sb2 + (s * (Sb3 + (s * (Sb4 + (s * (Sb5 + (s * (Sb6 + (s * Sb7)))))))))))));
        return r / q;
    }
}
