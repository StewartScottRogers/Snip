using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>hypot</c>: the square root of the sum of the arguments' squares (C's <c>hypot</c>).
/// </summary>
internal sealed class JqHypotBuiltin() : JqBinaryLibmBuiltin("hypot", CMathLibrary.Current.Hypot);
