using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>nearbyint</c>: the input rounded to an integer, halves to even (C's <c>nearbyint</c>).
/// </summary>
internal sealed class JqNearbyintBuiltin() : JqUnaryLibmBuiltin("nearbyint", CFloatingPoint.RoundHalfToEven);
