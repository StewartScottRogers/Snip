using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>atanh</c>: the inverse hyperbolic tangent of the input (C's <c>atanh</c>).
/// </summary>
internal sealed class JqAtanhBuiltin() : JqUnaryLibmBuiltin("atanh", double.Atanh);
