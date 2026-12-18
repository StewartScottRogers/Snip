using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>asinh</c>: the inverse hyperbolic sine of the input (C's <c>asinh</c>).
/// </summary>
internal sealed class JqAsinhBuiltin() : JqUnaryLibmBuiltin("asinh", double.Asinh);
