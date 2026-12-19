using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>scalbln</c>: the first argument times 2 to the power of the second, truncated to a C <c>long</c> (C's
/// <c>scalbln</c>). A <c>long</c> is 32 bits on Windows and 64 bits on Linux and macOS.
/// </summary>
/// <param name="longIs64Bits">Whether the platform's C <c>long</c> is 64 bits.</param>
internal sealed class JqScalblnBuiltin(bool longIs64Bits) : JqBinaryLibmBuiltin("scalbln", (x, y) => CIntegerArguments.Scalbln(x, y, longIs64Bits));
