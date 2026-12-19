using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fdim</c>: the first argument less the second when that is positive, otherwise 0 (C's <c>fdim</c>).
/// </summary>
internal sealed class JqFdimBuiltin() : JqBinaryLibmBuiltin("fdim", CFloatingPoint.PositiveDifference);
