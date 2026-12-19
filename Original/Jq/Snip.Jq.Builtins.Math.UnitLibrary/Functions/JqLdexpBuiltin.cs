using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>ldexp</c>: the first argument times 2 to the power of the second, truncated to a C int (C's <c>ldexp</c>).
/// </summary>
internal sealed class JqLdexpBuiltin() : JqBinaryLibmBuiltin("ldexp", CIntegerArguments.Ldexp);
