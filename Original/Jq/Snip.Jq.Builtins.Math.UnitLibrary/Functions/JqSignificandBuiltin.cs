using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>significand</c>: the input scaled by a power of two into [1, 2) (C's <c>significand</c>).
/// </summary>
internal sealed class JqSignificandBuiltin() : JqUnaryLibmBuiltin("significand", CFloatingPoint.Significand);
