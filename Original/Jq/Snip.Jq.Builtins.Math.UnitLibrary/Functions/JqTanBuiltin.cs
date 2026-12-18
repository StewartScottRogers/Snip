using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>tan</c>: the tangent of the input, in radians (C's <c>tan</c>).
/// </summary>
internal sealed class JqTanBuiltin() : JqUnaryLibmBuiltin("tan", double.Tan);
