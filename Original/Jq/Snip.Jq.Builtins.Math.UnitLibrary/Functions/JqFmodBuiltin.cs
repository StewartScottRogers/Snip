using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fmod</c>: the remainder of the first argument divided by the second, the quotient truncated (C's <c>fmod</c>).
/// </summary>
internal sealed class JqFmodBuiltin() : JqBinaryLibmBuiltin("fmod", CFloatingPoint.TruncatedRemainder);
