using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>atan2</c>: the arc tangent of the first argument over the second, in radians (C's <c>atan2</c>).
/// </summary>
internal sealed class JqAtan2Builtin() : JqBinaryLibmBuiltin("atan2", double.Atan2);
