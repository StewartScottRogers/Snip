using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>rint</c>: the input rounded to an integer, halves to even (C's <c>rint</c>).
/// </summary>
internal sealed class JqRintBuiltin() : JqUnaryLibmBuiltin("rint", CFloatingPoint.RoundHalfToEven);
