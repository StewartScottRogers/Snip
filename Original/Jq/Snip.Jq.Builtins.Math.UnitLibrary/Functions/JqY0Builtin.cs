using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>y0</c>: the Bessel function of the second kind of order 0 (C's <c>y0</c>).
/// </summary>
internal sealed class JqY0Builtin() : JqUnaryLibmBuiltin("y0", CMathLibrary.Current.Y0);
