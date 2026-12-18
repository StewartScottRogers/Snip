using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>log1p</c>: the natural logarithm of one plus the input (C's <c>log1p</c>).
/// </summary>
internal sealed class JqLog1pBuiltin() : JqUnaryLibmBuiltin("log1p", CMathLibrary.Current.Log1p);
