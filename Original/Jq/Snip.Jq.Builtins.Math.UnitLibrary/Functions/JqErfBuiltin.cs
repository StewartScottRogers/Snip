using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>erf</c>: the error function of the input (C's <c>erf</c>).
/// </summary>
internal sealed class JqErfBuiltin() : JqUnaryLibmBuiltin("erf", CMathLibrary.Current.Erf);
