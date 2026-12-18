using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>lgamma_r</c>: the natural logarithm of the absolute value of the gamma function of the input and the gamma
/// function's sign, as <c>[logarithm, sign]</c> (C's <c>lgamma_r</c>). The logarithm is C's <c>lgamma</c>; the sign is
/// exact: -1 for -0 and for a negative non-integer whose floor is odd, otherwise 1 (negative integers, poles of the
/// gamma function, included).
/// </summary>
internal sealed class JqLgammaRBuiltin() : JqPairLibmBuiltin("lgamma_r", Split)
{
    private static (double Returned, double Stored) Split(double x) => (CMathLibrary.Current.Lgamma(x), Sign(x));

    private static double Sign(double x)
    {
        if (x == 0)
        {
            return double.IsNegative(x) ? -1 : 1;
        }

        return IsNegativeFraction(x) && double.Floor(x) % 2 != 0 ? -1 : 1;
    }

    private static bool IsNegativeFraction(double x) => x < 0 && double.IsFinite(x) && !double.IsInteger(x);
}
