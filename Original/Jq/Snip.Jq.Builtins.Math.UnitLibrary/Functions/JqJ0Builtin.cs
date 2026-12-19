using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>j0</c>: the Bessel function of the first kind of order 0 (C's <c>j0</c>).
/// </summary>
internal sealed class JqJ0Builtin() : JqUnaryLibmBuiltin("j0", CMathLibrary.Current.J0);
