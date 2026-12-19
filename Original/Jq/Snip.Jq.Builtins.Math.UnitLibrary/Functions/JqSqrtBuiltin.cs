using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>sqrt</c>: the square root of the input (C's <c>sqrt</c>).
/// </summary>
internal sealed class JqSqrtBuiltin() : JqUnaryLibmBuiltin("sqrt", double.Sqrt);
