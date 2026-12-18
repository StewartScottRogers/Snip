using Snip.Jq.Builtins.Math.Calling;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>fma</c>: the first argument times the second plus the third, rounded once (C's <c>fma</c>).
/// </summary>
internal sealed class JqFmaBuiltin() : JqTernaryLibmBuiltin("fma", double.FusedMultiplyAdd);
