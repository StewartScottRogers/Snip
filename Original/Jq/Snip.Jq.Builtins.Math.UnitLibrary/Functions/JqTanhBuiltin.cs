using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>tanh</c>: the hyperbolic tangent of the input (C's <c>tanh</c>).
/// </summary>
internal sealed class JqTanhBuiltin() : JqUnaryLibmBuiltin("tanh", double.Tanh);
