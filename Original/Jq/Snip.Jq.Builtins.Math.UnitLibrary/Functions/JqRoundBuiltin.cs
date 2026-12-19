using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>round</c>: the input rounded to an integer, halves away from zero (C's <c>round</c>).
/// </summary>
internal sealed class JqRoundBuiltin() : JqUnaryLibmBuiltin("round", CFloatingPoint.RoundHalfAwayFromZero);
