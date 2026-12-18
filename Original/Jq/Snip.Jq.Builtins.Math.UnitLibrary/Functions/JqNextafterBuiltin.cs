using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>nextafter</c>: the double next to the first argument in the direction of the second (C's <c>nextafter</c>).
/// </summary>
internal sealed class JqNextafterBuiltin() : JqBinaryLibmBuiltin("nextafter", CFloatingPoint.NextAfter);
