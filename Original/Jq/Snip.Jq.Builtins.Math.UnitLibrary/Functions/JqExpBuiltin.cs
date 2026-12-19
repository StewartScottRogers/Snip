using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>exp</c>: e to the power of the input (C's <c>exp</c>).
/// </summary>
internal sealed class JqExpBuiltin() : JqUnaryLibmBuiltin("exp", double.Exp);
