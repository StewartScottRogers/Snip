using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>floor</c>: the largest integer not above the input (C's <c>floor</c>).
/// </summary>
internal sealed class JqFloorBuiltin() : JqUnaryLibmBuiltin("floor", double.Floor);
