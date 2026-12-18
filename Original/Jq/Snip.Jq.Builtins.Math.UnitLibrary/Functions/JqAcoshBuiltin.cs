using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>acosh</c>: the inverse hyperbolic cosine of the input (C's <c>acosh</c>).
/// </summary>
internal sealed class JqAcoshBuiltin() : JqUnaryLibmBuiltin("acosh", double.Acosh);
