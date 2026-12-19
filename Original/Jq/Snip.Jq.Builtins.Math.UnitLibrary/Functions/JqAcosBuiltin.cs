using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>acos</c>: the arc cosine of the input, in radians (C's <c>acos</c>).
/// </summary>
internal sealed class JqAcosBuiltin() : JqUnaryLibmBuiltin("acos", double.Acos);
