using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>nexttoward</c>: the double next to the first argument in the direction of the second (C's <c>nexttoward</c>).
/// </summary>
internal sealed class JqNexttowardBuiltin() : JqBinaryLibmBuiltin("nexttoward", CFloatingPoint.NextAfter);
