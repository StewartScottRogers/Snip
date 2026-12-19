using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>ceil</c>: the smallest integer not below the input (C's <c>ceil</c>).
/// </summary>
internal sealed class JqCeilBuiltin() : JqUnaryLibmBuiltin("ceil", double.Ceiling);
