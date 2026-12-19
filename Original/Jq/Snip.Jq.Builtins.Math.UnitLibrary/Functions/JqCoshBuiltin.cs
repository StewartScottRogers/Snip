using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>cosh</c>: the hyperbolic cosine of the input (C's <c>cosh</c>).
/// </summary>
internal sealed class JqCoshBuiltin() : JqUnaryLibmBuiltin("cosh", double.Cosh);
