using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>remainder</c>: the first argument less the nearest integer multiple of the second, halves to even (C's <c>remainder</c>).
/// </summary>
internal sealed class JqRemainderBuiltin() : JqBinaryLibmBuiltin("remainder", FdlibmRemainder.Remainder);
