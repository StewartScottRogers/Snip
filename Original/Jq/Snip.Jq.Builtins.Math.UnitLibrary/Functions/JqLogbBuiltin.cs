using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>logb</c>: the input's unbiased binary exponent (C's <c>logb</c>).
/// </summary>
internal sealed class JqLogbBuiltin() : JqUnaryLibmBuiltin("logb", CFloatingPoint.Exponent);
