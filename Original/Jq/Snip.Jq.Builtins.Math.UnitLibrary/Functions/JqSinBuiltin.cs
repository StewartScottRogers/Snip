using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>sin</c>: the sine of the input, in radians (C's <c>sin</c>).
/// </summary>
internal sealed class JqSinBuiltin() : JqUnaryLibmBuiltin("sin", double.Sin);
