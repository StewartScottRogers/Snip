using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>y1</c>: the Bessel function of the second kind of order 1 (C's <c>y1</c>).
/// </summary>
internal sealed class JqY1Builtin() : JqUnaryLibmBuiltin("y1", CMathLibrary.Current.Y1);
