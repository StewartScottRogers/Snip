using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>frexp</c>: the input as <c>[fraction, exponent]</c>, the fraction in [0.5, 1) (C's <c>frexp</c>).
/// </summary>
/// <param name="nonFiniteExponent">The exponent the platform's C library gives an infinity or not a number.</param>
internal sealed class JqFrexpBuiltin(int nonFiniteExponent) : JqPairLibmBuiltin("frexp", x => CFloatingPoint.SplitExponent(x, nonFiniteExponent));
