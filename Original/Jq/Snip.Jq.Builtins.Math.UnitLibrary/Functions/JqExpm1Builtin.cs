using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>expm1</c>: e to the power of the input, less one (C's <c>expm1</c>).
/// </summary>
internal sealed class JqExpm1Builtin() : JqUnaryLibmBuiltin("expm1", CMathLibrary.Current.Expm1);
