using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>jn</c>: the Bessel function of the first kind of the first argument's order (truncated to a C int) at the second (C's <c>jn</c>).
/// </summary>
internal sealed class JqJnBuiltin() : JqAnyOrderLibmBuiltin("jn", CIntegerArguments.Jn);
