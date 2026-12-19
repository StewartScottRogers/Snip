using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>lgamma</c>: the natural logarithm of the absolute value of the gamma function of the input (C's <c>lgamma</c>).
/// </summary>
internal sealed class JqLgammaBuiltin() : JqUnaryLibmBuiltin("lgamma", CMathLibrary.Current.Lgamma);
