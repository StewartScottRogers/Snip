using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>yn</c>: the Bessel function of the second kind of the first argument's order (truncated to a C int) at the second (C's <c>yn</c>).
/// </summary>
internal sealed class JqYnBuiltin() : JqAnyOrderLibmBuiltin("yn", CIntegerArguments.Yn);
