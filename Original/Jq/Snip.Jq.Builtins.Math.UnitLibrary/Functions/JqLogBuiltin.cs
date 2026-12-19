using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>log</c>: the natural logarithm of the input (C's <c>log</c>).
/// </summary>
internal sealed class JqLogBuiltin() : JqUnaryLibmBuiltin("log", double.Log);
