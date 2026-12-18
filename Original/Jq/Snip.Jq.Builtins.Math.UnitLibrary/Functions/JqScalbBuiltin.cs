using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>scalb</c>: the first argument times 2 to the power of the second, which must be an integer (C's <c>scalb</c>).
/// </summary>
internal sealed class JqScalbBuiltin() : JqBinaryLibmBuiltin("scalb", CFloatingPoint.ScaleByDouble);
