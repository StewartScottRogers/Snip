using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>j1</c>: the Bessel function of the first kind of order 1 (C's <c>j1</c>).
/// </summary>
internal sealed class JqJ1Builtin() : JqUnaryLibmBuiltin("j1", CMathLibrary.Current.J1);
