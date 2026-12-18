using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fabs</c>: the absolute value of the input (C's <c>fabs</c>).
/// </summary>
internal sealed class JqFabsBuiltin() : JqUnaryLibmBuiltin("fabs", double.Abs);
