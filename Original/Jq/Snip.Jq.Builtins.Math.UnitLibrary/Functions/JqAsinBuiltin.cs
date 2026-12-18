using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>asin</c>: the arc sine of the input, in radians (C's <c>asin</c>).
/// </summary>
internal sealed class JqAsinBuiltin() : JqUnaryLibmBuiltin("asin", double.Asin);
