using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>log10</c>: the base-10 logarithm of the input (C's <c>log10</c>).
/// </summary>
internal sealed class JqLog10Builtin() : JqUnaryLibmBuiltin("log10", double.Log10);
