using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>exp2</c>: 2 to the power of the input (C's <c>exp2</c>).
/// </summary>
internal sealed class JqExp2Builtin() : JqUnaryLibmBuiltin("exp2", CMathLibrary.Current.Exp2);
