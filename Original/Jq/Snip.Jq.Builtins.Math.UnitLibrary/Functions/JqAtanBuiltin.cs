using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>atan</c>: the arc tangent of the input, in radians (C's <c>atan</c>).
/// </summary>
internal sealed class JqAtanBuiltin() : JqUnaryLibmBuiltin("atan", double.Atan);
