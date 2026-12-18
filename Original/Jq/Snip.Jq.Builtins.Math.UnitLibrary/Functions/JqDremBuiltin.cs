using Snip.Jq.Builtins.Math.Calling;
using Snip.Jq.Builtins.Math.Libm;

namespace Snip.Jq.Builtins.Math.Functions;

/// <summary>
/// jq's <c>drem</c>: glibc's other name for remainder (C's <c>drem</c>).
/// </summary>
internal sealed class JqDremBuiltin() : JqBinaryLibmBuiltin("drem", FdlibmRemainder.Remainder);
