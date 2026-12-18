using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>log2</c>: the base-2 logarithm of the input (C's <c>log2</c>).
/// </summary>
internal sealed class JqLog2Builtin() : JqUnaryLibmBuiltin("log2", double.Log2);
