using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>tgamma</c>: the gamma function of the input (C's <c>tgamma</c>).
/// </summary>
internal sealed class JqTgammaBuiltin() : JqUnaryLibmBuiltin("tgamma", CMathLibrary.Current.Tgamma);
