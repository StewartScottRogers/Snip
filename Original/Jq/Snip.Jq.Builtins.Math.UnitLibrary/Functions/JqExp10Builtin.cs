using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>exp10</c>: 10 to the power of the input (C's <c>exp10</c>).
/// </summary>
internal sealed class JqExp10Builtin() : JqUnaryLibmBuiltin("exp10", CMathLibrary.Current.Exp10);
