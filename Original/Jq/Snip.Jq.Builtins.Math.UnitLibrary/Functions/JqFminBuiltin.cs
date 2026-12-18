using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fmin</c>: the smaller argument, ignoring one that is not a number (C's <c>fmin</c>).
/// </summary>
internal sealed class JqFminBuiltin() : JqBinaryLibmBuiltin("fmin", CFloatingPoint.Minimum);
